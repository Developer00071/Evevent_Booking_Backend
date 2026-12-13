using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.DTOs.Auth;
using Application.Exceptions;
using Application.Options;
using Application.Services;
using Application.UnitTests.Fakes;
using Domain.Entities;
using Domain.Enums;
using NSubstitute;

namespace Application.UnitTests.Services;

public class AuthServiceTests
{
    private const string Password = "Str0ng!Pass";

    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly IAttendeeRepository attendees = Substitute.For<IAttendeeRepository>();
    private readonly IOrganizerRepository organizers = Substitute.For<IOrganizerRepository>();
    private readonly IEmailService email = Substitute.For<IEmailService>();
    private readonly UnitOfWorkFake unitOfWork = new();
    private readonly FakePasswordHasher hasher = new();
    private readonly FakeTokenService tokens = new();
    private readonly FakeTimeProvider clock = new();
    private readonly AuthOptions options = new() { MaxFailedLoginAttempts = 3, LockoutMinutes = 15, FrontendBaseUrl = "https://app.test" };
    private readonly List<RefreshToken> addedRefreshTokens = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public AuthServiceTests()
    {
        users.When(repository => repository.AddRefreshToken(Arg.Any<RefreshToken>()))
            .Do(call => addedRefreshTokens.Add(call.Arg<RefreshToken>()));
    }

    private AuthService CreateService(ICurrentUser? currentUser = null) => new(
        users, attendees, organizers, unitOfWork, hasher, tokens, email, currentUser ?? FakeCurrentUser.Anonymous,
        new JwtOptions { RefreshTokenDays = 7 }, options, clock);

    private User GivenUser(bool confirmed = true)
    {
        var user = new User
        {
            Id = 5, Email = "alice@example.com", FullName = "Alice", PasswordHash = hasher.Hash(Password),
            Role = UserRole.Attendee, EmailConfirmed = confirmed, Attendee = new Attendee { Id = 1 }
        };
        users.GetByEmailAsync(user.Email, Arg.Any<CancellationToken>()).Returns(user);
        users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    private static LoginDto Login(string password = Password) => new() { Email = " Alice@Example.com ", Password = password };

    [Fact]
    public async Task Login_UnknownEmail_ThrowsUnauthorized_WithSameMessageAsWrongPassword()
    {
        var unknown = await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().LoginAsync(Login(), Ct));
        GivenUser();
        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().LoginAsync(Login("Wrong!123"), Ct));

        Assert.Equal(unknown.Message, wrongPassword.Message);
    }

    [Fact]
    public async Task Login_WrongPasswordTooManyTimes_LocksTheAccount()
    {
        var user = GivenUser();
        var service = CreateService();

        for (var attempt = 0; attempt < options.MaxFailedLoginAttempts; attempt++)
        {
            await Assert.ThrowsAsync<UnauthorizedException>(() => service.LoginAsync(Login("Wrong!123"), Ct));
        }

        Assert.Equal(clock.UtcNow.AddMinutes(options.LockoutMinutes), user.LockoutEnd);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.LoginAsync(Login(), Ct));
    }

    [Fact]
    public async Task Login_WithUnconfirmedEmail_ThrowsForbidden()
    {
        GivenUser(confirmed: false);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().LoginAsync(Login(), Ct));
    }

    [Fact]
    public async Task Login_Valid_ReturnsTokens_AndStoresOnlyTheRefreshTokenHash()
    {
        var user = GivenUser();
        user.FailedLoginAttempts = 2;

        var result = await CreateService().LoginAsync(Login(), Ct);

        Assert.Equal("access-5", result.Response.AccessToken);
        Assert.Equal(1, result.Response.User.AttendeeId);
        var stored = Assert.Single(addedRefreshTokens);
        Assert.Equal(tokens.Hash(result.RefreshToken), stored.TokenHash);
        Assert.NotEqual(result.RefreshToken, stored.TokenHash);
        Assert.Equal(clock.UtcNow.AddDays(7), stored.ExpiresAt);
        Assert.Equal(0, user.FailedLoginAttempts);
    }

    [Fact]
    public async Task Refresh_Valid_RotatesTheToken()
    {
        var user = GivenUser();
        var current = new RefreshToken { UserId = user.Id, User = user, TokenHash = tokens.Hash("old"), ExpiresAt = clock.UtcNow.AddDays(1) };
        users.GetRefreshTokenAsync(tokens.Hash("old"), Arg.Any<CancellationToken>()).Returns(current);

        var result = await CreateService().RefreshAsync("old", Ct);

        Assert.Equal(clock.UtcNow, current.RevokedAt);
        Assert.Equal(tokens.Hash(result.RefreshToken), current.ReplacedByTokenHash);
        Assert.NotEqual("old", result.RefreshToken);
    }

    [Fact]
    public async Task Refresh_WithAlreadyUsedToken_RevokesAllSessionsOfTheUser()
    {
        var user = GivenUser();
        var reused = new RefreshToken
        {
            UserId = user.Id, User = user, TokenHash = tokens.Hash("stolen"),
            ExpiresAt = clock.UtcNow.AddDays(1), RevokedAt = clock.UtcNow.AddMinutes(-1)
        };
        users.GetRefreshTokenAsync(tokens.Hash("stolen"), Arg.Any<CancellationToken>()).Returns(reused);

        await Assert.ThrowsAsync<UnauthorizedException>(() => CreateService().RefreshAsync("stolen", Ct));

        await users.Received(1).RevokeAllRefreshTokensAsync(user.Id, clock.UtcNow, Arg.Any<CancellationToken>());
        Assert.Empty(addedRefreshTokens);
    }

    [Fact]
    public async Task Register_WithTakenEmail_ThrowsConflict()
    {
        users.EmailExistsAsync("alice@example.com", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<ConflictException>(() => CreateService().RegisterAttendeeAsync(
            new RegisterDto { FullName = "Alice", Email = "ALICE@example.com", Password = Password }, Ct));
    }

    [Fact]
    public async Task Register_CreatesUnconfirmedAttendee_AndSendsConfirmationLink()
    {
        User? created = null;
        users.When(repository => repository.Add(Arg.Any<User>())).Do(call => created = call.Arg<User>());
        unitOfWork.OnSave = () => created!.Id = created.Id == 0 ? 11 : created.Id;

        var result = await CreateService().RegisterAttendeeAsync(
            new RegisterDto { FullName = " Bob ", Email = "Bob@Example.com", Password = Password }, Ct);

        Assert.NotNull(created);
        Assert.Equal("bob@example.com", created.Email);
        Assert.Equal(hasher.Hash(Password), created.PasswordHash);
        Assert.False(result.EmailConfirmed);
        Assert.NotNull(created.Attendee);
        await email.Received(1).SendEmailConfirmationAsync("bob@example.com", "Bob",
            Arg.Is<string>(link => link.StartsWith("https://app.test/confirm-email?userId=11&token=")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResetPassword_WithExpiredToken_ThrowsBadRequest()
    {
        var user = GivenUser();
        users.GetUserTokenAsync(user.Id, UserTokenPurpose.PasswordReset, tokens.Hash("reset"), Arg.Any<CancellationToken>())
            .Returns(new UserToken { UserId = user.Id, ExpiresAt = clock.UtcNow.AddSeconds(-1) });

        await Assert.ThrowsAsync<BadRequestException>(() => CreateService().ResetPasswordAsync(
            new ResetPasswordDto { UserId = user.Id, Token = "reset", NewPassword = "N3w!Password" }, Ct));
        Assert.Equal(hasher.Hash(Password), user.PasswordHash);
    }

    [Fact]
    public async Task ResetPassword_Valid_ChangesPassword_AndSignsOutEverywhere()
    {
        var user = GivenUser();
        user.LockoutEnd = clock.UtcNow.AddMinutes(5);
        var token = new UserToken { UserId = user.Id, ExpiresAt = clock.UtcNow.AddMinutes(30) };
        users.GetUserTokenAsync(user.Id, UserTokenPurpose.PasswordReset, tokens.Hash("reset"), Arg.Any<CancellationToken>()).Returns(token);

        await CreateService().ResetPasswordAsync(new ResetPasswordDto { UserId = user.Id, Token = "reset", NewPassword = "N3w!Password" }, Ct);

        Assert.Equal(hasher.Hash("N3w!Password"), user.PasswordHash);
        Assert.Equal(clock.UtcNow, token.UsedAt);
        Assert.Null(user.LockoutEnd);
        await users.Received(1).RevokeAllRefreshTokensAsync(user.Id, clock.UtcNow, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ForgotPassword_ForUnknownEmail_DoesNotRevealAnything()
    {
        await CreateService().ForgotPasswordAsync(new EmailDto { Email = "ghost@example.com" }, Ct);

        await email.DidNotReceiveWithAnyArgs().SendPasswordResetAsync(default!, default!, default!, Ct);
    }
}
