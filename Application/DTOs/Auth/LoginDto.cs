namespace Application.DTOs.Auth;

public class LoginDto
{
    /// <example>alice@example.com</example>
    public string Email { get; set; } = string.Empty;

    /// <example>Demo123!</example>
    public string Password { get; set; } = string.Empty;
}
