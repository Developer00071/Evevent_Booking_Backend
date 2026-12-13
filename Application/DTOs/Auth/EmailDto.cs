namespace Application.DTOs.Auth;

/// <summary>Email address for "forgot password" and "resend confirmation".</summary>
public class EmailDto
{
    public string Email { get; set; } = string.Empty;
}
