namespace Application.DTOs.Auth;

/// <summary>Registration of an attendee account.</summary>
public class RegisterDto
{
    /// <example>John Doe</example>
    public string FullName { get; set; } = string.Empty;

    /// <example>john@example.com</example>
    public string Email { get; set; } = string.Empty;

    /// <summary>At least 8 characters with upper and lower case letters, a digit and a symbol.</summary>
    /// <example>Str0ng!Pass</example>
    public string Password { get; set; } = string.Empty;
}
