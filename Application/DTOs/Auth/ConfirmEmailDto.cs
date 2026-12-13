namespace Application.DTOs.Auth;

public class ConfirmEmailDto
{
    public int UserId { get; set; }

    /// <summary>The token from the confirmation link.</summary>
    public string Token { get; set; } = string.Empty;
}
