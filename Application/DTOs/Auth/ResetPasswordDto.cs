namespace Application.DTOs.Auth;

public class ResetPasswordDto
{
    public int UserId { get; set; }

    /// <summary>The token from the reset link.</summary>
    public string Token { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}
