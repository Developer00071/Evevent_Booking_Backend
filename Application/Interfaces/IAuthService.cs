using Application.DTOs.Auth;

namespace Application.Interfaces;

public interface IAuthService
{
    Task<CurrentUserDto> RegisterAttendeeAsync(RegisterDto dto, CancellationToken cancellationToken = default);
    Task<CurrentUserDto> RegisterOrganizerAsync(RegisterOrganizerDto dto, CancellationToken cancellationToken = default);
    Task<AuthResult> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);

    /// <summary>Rotates the refresh token: the old one is revoked and a new pair is issued.</summary>
    Task<AuthResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken = default);
    Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken cancellationToken = default);
    Task ConfirmEmailAsync(ConfirmEmailDto dto, CancellationToken cancellationToken = default);
    Task ResendConfirmationAsync(EmailDto dto, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(EmailDto dto, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(ChangePasswordDto dto, CancellationToken cancellationToken = default);
}
