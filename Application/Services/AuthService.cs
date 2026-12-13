using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.DTOs.Auth;
using Application.Exceptions;
using Application.Interfaces;
using Application.Options;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class AuthService(
    IUserRepository userRepository,
    IAttendeeRepository attendeeRepository,
    IOrganizerRepository organizerRepository,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IEmailService emailService,
    ICurrentUser currentUser,
    JwtOptions jwtOptions,
    AuthOptions authOptions,
    TimeProvider timeProvider) : IAuthService
{
    private const string InvalidCredentials = "Invalid email or password.";
    private const string InvalidLink = "The link is invalid or has expired.";

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<CurrentUserDto> RegisterAttendeeAsync(RegisterDto dto, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(dto.Email);
        await EnsureEmailIsFreeAsync(email, cancellationToken);
        if (await attendeeRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("Email is already registered.");
        }

        var user = NewUser(dto, email, UserRole.Attendee);
        user.Attendee = new Attendee { FullName = user.FullName, Email = email, RegisteredAt = UtcNow };
        userRepository.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await SendConfirmationIfRequiredAsync(user, cancellationToken);
        return ToDto(user);
    }

    public async Task<CurrentUserDto> RegisterOrganizerAsync(RegisterOrganizerDto dto, CancellationToken cancellationToken = default)
    {
        var email = NormalizeEmail(dto.Email);
        await EnsureEmailIsFreeAsync(email, cancellationToken);
        if (await organizerRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("An organizer with this email already exists.");
        }

        var user = NewUser(dto, email, UserRole.Organizer);
        user.Organizer = new Organizer
        {
            CompanyName = dto.CompanyName.Trim(),
            ContactEmail = email,
            Phone = string.IsNullOrWhiteSpace(dto.Phone) ? null : dto.Phone.Trim()
        };
        userRepository.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await SendConfirmationIfRequiredAsync(user, cancellationToken);
        return ToDto(user);
    }

    public async Task<AuthResult> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByEmailAsync(NormalizeEmail(dto.Email), cancellationToken);
        if (user is null)
        {
            // Same error and similar timing as a wrong password: the API does not reveal which emails exist.
            passwordHasher.Verify(DummyHash, dto.Password);
            throw new UnauthorizedException(InvalidCredentials);
        }

        if (user.LockoutEnd > UtcNow)
        {
            throw new ForbiddenException("The account is temporarily locked after too many failed attempts. Try again later.");
        }

        var (verified, needsRehash) = passwordHasher.Verify(user.PasswordHash, dto.Password);
        if (!verified)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= authOptions.MaxFailedLoginAttempts)
            {
                user.LockoutEnd = UtcNow.AddMinutes(authOptions.LockoutMinutes);
                user.FailedLoginAttempts = 0;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException(InvalidCredentials);
        }

        if (authOptions.RequireConfirmedEmail && !user.EmailConfirmed)
        {
            throw new ForbiddenException("Email is not confirmed. Check your inbox or request a new confirmation link.");
        }

        if (needsRehash)
        {
            user.PasswordHash = passwordHasher.Hash(dto.Password);
        }

        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.LastLoginAt = UtcNow;
        var result = IssueTokens(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new UnauthorizedException("Refresh token is missing.");
        }

        var stored = await userRepository.GetRefreshTokenAsync(tokenService.Hash(refreshToken), cancellationToken)
            ?? throw new UnauthorizedException("Invalid refresh token.");

        if (stored.RevokedAt is not null)
        {
            // A revoked token was presented again: it may have been stolen. Sign the user out everywhere.
            await userRepository.RevokeAllRefreshTokensAsync(stored.UserId, UtcNow, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedException("Refresh token was already used. Please sign in again.");
        }
        if (stored.ExpiresAt <= UtcNow)
        {
            throw new UnauthorizedException("Refresh token has expired. Please sign in again.");
        }
        if (stored.User.LockoutEnd > UtcNow)
        {
            throw new ForbiddenException("The account is temporarily locked.");
        }

        var result = IssueTokens(stored.User);
        stored.RevokedAt = UtcNow;
        stored.ReplacedByTokenHash = tokenService.Hash(result.RefreshToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var stored = await userRepository.GetRefreshTokenAsync(tokenService.Hash(refreshToken), cancellationToken);
        if (stored is not null && stored.RevokedAt is null)
        {
            stored.RevokedAt = UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default) =>
        ToDto(await GetCurrentUserEntityAsync(cancellationToken));

    public async Task ConfirmEmailAsync(ConfirmEmailDto dto, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(dto.UserId, cancellationToken)
            ?? throw new BadRequestException(InvalidLink);
        if (user.EmailConfirmed)
        {
            return;
        }

        var token = await GetValidUserTokenAsync(user.Id, UserTokenPurpose.EmailConfirmation, dto.Token, cancellationToken);
        token.UsedAt = UtcNow;
        user.EmailConfirmed = true;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ResendConfirmationAsync(EmailDto dto, CancellationToken cancellationToken = default)
    {
        // Always succeeds from the client's point of view (no user enumeration).
        var user = await userRepository.GetByEmailAsync(NormalizeEmail(dto.Email), cancellationToken);
        if (user is { EmailConfirmed: false })
        {
            await SendConfirmationAsync(user, cancellationToken);
        }
    }

    public async Task ForgotPasswordAsync(EmailDto dto, CancellationToken cancellationToken = default)
    {
        // Always succeeds from the client's point of view (no user enumeration).
        var user = await userRepository.GetByEmailAsync(NormalizeEmail(dto.Email), cancellationToken);
        if (user is null)
        {
            return;
        }

        var token = await CreateUserTokenAsync(
            user, UserTokenPurpose.PasswordReset, TimeSpan.FromMinutes(authOptions.PasswordResetTokenMinutes), cancellationToken);
        await emailService.SendPasswordResetAsync(user.Email, user.FullName, BuildLink("reset-password", user.Id, token), cancellationToken);
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(dto.UserId, cancellationToken)
            ?? throw new BadRequestException(InvalidLink);
        var token = await GetValidUserTokenAsync(user.Id, UserTokenPurpose.PasswordReset, dto.Token, cancellationToken);

        token.UsedAt = UtcNow;
        user.PasswordHash = passwordHasher.Hash(dto.NewPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;
        user.EmailConfirmed = true; // the user has just proven access to the mailbox
        await userRepository.RevokeAllRefreshTokensAsync(user.Id, UtcNow, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(ChangePasswordDto dto, CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentUserEntityAsync(cancellationToken);
        if (!passwordHasher.Verify(user.PasswordHash, dto.CurrentPassword).Verified)
        {
            throw new BadRequestException("Current password is incorrect.");
        }

        user.PasswordHash = passwordHasher.Hash(dto.NewPassword);
        await userRepository.RevokeAllRefreshTokensAsync(user.Id, UtcNow, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private AuthResult IssueTokens(User user)
    {
        var (accessToken, accessExpiresAt) = tokenService.CreateAccessToken(user);
        var refreshToken = tokenService.GenerateSecureToken();
        var refreshExpiresAt = UtcNow.AddDays(jwtOptions.RefreshTokenDays);
        userRepository.AddRefreshToken(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = tokenService.Hash(refreshToken),
            CreatedAt = UtcNow,
            ExpiresAt = refreshExpiresAt
        });

        var response = new AuthResponseDto { AccessToken = accessToken, AccessTokenExpiresAt = accessExpiresAt, User = ToDto(user) };
        return new AuthResult(response, refreshToken, refreshExpiresAt);
    }

    private async Task<User> GetCurrentUserEntityAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new UnauthorizedException("Authentication is required.");
        return await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new UnauthorizedException("The account no longer exists.");
    }

    private async Task EnsureEmailIsFreeAsync(string email, CancellationToken cancellationToken)
    {
        if (await userRepository.EmailExistsAsync(email, cancellationToken))
        {
            throw new ConflictException("Email is already registered.");
        }
    }

    private User NewUser(RegisterDto dto, string email, UserRole role) => new()
    {
        Email = email,
        FullName = dto.FullName.Trim(),
        PasswordHash = passwordHasher.Hash(dto.Password),
        Role = role,
        EmailConfirmed = !authOptions.RequireConfirmedEmail,
        CreatedAt = UtcNow
    };

    private async Task SendConfirmationIfRequiredAsync(User user, CancellationToken cancellationToken)
    {
        if (authOptions.RequireConfirmedEmail)
        {
            await SendConfirmationAsync(user, cancellationToken);
        }
    }

    private async Task SendConfirmationAsync(User user, CancellationToken cancellationToken)
    {
        var token = await CreateUserTokenAsync(
            user, UserTokenPurpose.EmailConfirmation, TimeSpan.FromHours(authOptions.EmailConfirmationTokenHours), cancellationToken);
        await emailService.SendEmailConfirmationAsync(user.Email, user.FullName, BuildLink("confirm-email", user.Id, token), cancellationToken);
    }

    /// <summary>Creates a one-time token (only its hash is stored); previous unused tokens of the same purpose stop working.</summary>
    private async Task<string> CreateUserTokenAsync(User user, UserTokenPurpose purpose, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        await userRepository.InvalidateUserTokensAsync(user.Id, purpose, UtcNow, cancellationToken);
        var token = tokenService.GenerateSecureToken();
        userRepository.AddUserToken(new UserToken
        {
            UserId = user.Id,
            Purpose = purpose,
            TokenHash = tokenService.Hash(token),
            CreatedAt = UtcNow,
            ExpiresAt = UtcNow.Add(lifetime)
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return token;
    }

    private async Task<UserToken> GetValidUserTokenAsync(int userId, UserTokenPurpose purpose, string token, CancellationToken cancellationToken)
    {
        var stored = await userRepository.GetUserTokenAsync(userId, purpose, tokenService.Hash(token), cancellationToken);
        if (stored is null || stored.ExpiresAt <= UtcNow)
        {
            throw new BadRequestException(InvalidLink);
        }

        return stored;
    }

    private string BuildLink(string path, int userId, string token) =>
        $"{authOptions.FrontendBaseUrl.TrimEnd('/')}/{path}?userId={userId}&token={Uri.EscapeDataString(token)}";

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static CurrentUserDto ToDto(User user) => new()
    {
        Id = user.Id,
        Email = user.Email,
        FullName = user.FullName,
        Role = user.Role.ToString(),
        EmailConfirmed = user.EmailConfirmed,
        AttendeeId = user.Attendee?.Id,
        OrganizerId = user.Organizer?.Id
    };

    /// <summary>A real hash of a random password, used to keep login timing equal for unknown emails.</summary>
    private static string? dummyHash;

    private string DummyHash => dummyHash ??= passwordHasher.Hash(Guid.NewGuid().ToString());
}
