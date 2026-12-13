using Domain.Entities;

namespace Application.Abstractions.Security;

public interface ITokenService
{
    /// <summary>Signed JWT with user id, email, role and profile ids.</summary>
    (string Token, DateTime ExpiresAt) CreateAccessToken(User user);

    /// <summary>Cryptographically random, URL-safe token (refresh, email confirmation, password reset).</summary>
    string GenerateSecureToken();

    /// <summary>SHA-256 hex hash used to store tokens in the database.</summary>
    string Hash(string token);
}
