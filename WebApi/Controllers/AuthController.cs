using Application.Common;
using Application.DTOs.Auth;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebApi.Security;

namespace WebApi.Controllers;

/// <summary>
/// Registration, sign-in and account security. Access token: short-lived JWT in the response body
/// (send it as "Authorization: Bearer ..."). Refresh token: HttpOnly cookie, rotated on every refresh.
/// </summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController(IAuthService authService) : ControllerBase
{
    /// <summary>Registers an attendee account and sends a confirmation email.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<Response<CurrentUserDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<Response<CurrentUserDto>>> Register(RegisterDto dto, CancellationToken cancellationToken)
    {
        var user = await authService.RegisterAttendeeAsync(dto, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            Response<CurrentUserDto>.Ok(user, "Account created. Check your email to confirm the address."));
    }

    /// <summary>Registers an organizer account with a company profile and sends a confirmation email.</summary>
    [HttpPost("register-organizer")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<Response<CurrentUserDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<Response<CurrentUserDto>>> RegisterOrganizer(RegisterOrganizerDto dto, CancellationToken cancellationToken)
    {
        var user = await authService.RegisterOrganizerAsync(dto, cancellationToken);
        return StatusCode(StatusCodes.Status201Created,
            Response<CurrentUserDto>.Ok(user, "Account created. Check your email to confirm the address."));
    }

    /// <summary>Signs in. Returns the access token; the refresh token is set as an HttpOnly cookie.</summary>
    /// <remarks>Locked for a while after 5 wrong passwords in a row.</remarks>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<Response<AuthResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<Response<AuthResponseDto>>> Login(LoginDto dto, CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(dto, cancellationToken);
        RefreshTokenCookie.Set(Response, result.RefreshToken, result.RefreshTokenExpiresAt);
        return Ok(Response<AuthResponseDto>.Ok(result.Response));
    }

    /// <summary>Issues a new access token using the refresh-token cookie. The refresh token is rotated.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType<Response<AuthResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Response<AuthResponseDto>>> Refresh(CancellationToken cancellationToken)
    {
        try
        {
            var result = await authService.RefreshAsync(RefreshTokenCookie.Read(Request) ?? string.Empty, cancellationToken);
            RefreshTokenCookie.Set(Response, result.RefreshToken, result.RefreshTokenExpiresAt);
            return Ok(Response<AuthResponseDto>.Ok(result.Response));
        }
        catch (Application.Exceptions.UnauthorizedException)
        {
            RefreshTokenCookie.Delete(Response);
            throw;
        }
    }

    /// <summary>Signs out: revokes the refresh token and deletes the cookie.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(RefreshTokenCookie.Read(Request), cancellationToken);
        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }

    /// <summary>Returns the signed-in user.</summary>
    [HttpGet("me")]
    [ProducesResponseType<Response<CurrentUserDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Response<CurrentUserDto>>> Me(CancellationToken cancellationToken)
    {
        return Ok(Response<CurrentUserDto>.Ok(await authService.GetCurrentUserAsync(cancellationToken)));
    }

    /// <summary>Confirms the email address with the one-time token from the email.</summary>
    [HttpPost("confirm-email")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<Response<string>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Response<string>>> ConfirmEmail(ConfirmEmailDto dto, CancellationToken cancellationToken)
    {
        await authService.ConfirmEmailAsync(dto, cancellationToken);
        return Ok(Response<string>.Ok("confirmed", "Email confirmed. You can sign in now."));
    }

    /// <summary>Sends a new confirmation email. Always returns 200, whether the email exists or not.</summary>
    [HttpPost("resend-confirmation")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<Response<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<Response<string>>> ResendConfirmation(EmailDto dto, CancellationToken cancellationToken)
    {
        await authService.ResendConfirmationAsync(dto, cancellationToken);
        return Ok(Response<string>.Ok("sent", "If the account exists and is not confirmed, a new email has been sent."));
    }

    /// <summary>Sends a password reset link. Always returns 200, whether the email exists or not.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<Response<string>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<Response<string>>> ForgotPassword(EmailDto dto, CancellationToken cancellationToken)
    {
        await authService.ForgotPasswordAsync(dto, cancellationToken);
        return Ok(Response<string>.Ok("sent", "If the account exists, a password reset link has been sent."));
    }

    /// <summary>Sets a new password with the one-time token from the email. Signs out all sessions.</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<Response<string>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Response<string>>> ResetPassword(ResetPasswordDto dto, CancellationToken cancellationToken)
    {
        await authService.ResetPasswordAsync(dto, cancellationToken);
        return Ok(Response<string>.Ok("reset", "Password changed. Sign in with the new password."));
    }

    /// <summary>Changes the password of the signed-in user. Signs out all other sessions.</summary>
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto dto, CancellationToken cancellationToken)
    {
        await authService.ChangePasswordAsync(dto, cancellationToken);
        RefreshTokenCookie.Delete(Response);
        return NoContent();
    }
}
