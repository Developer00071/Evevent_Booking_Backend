using Application.Abstractions.Security;
using Domain.Entities;

namespace Application.UnitTests.Fakes;

/// <summary>Readable, deterministic stand-in for the PBKDF2 hasher.</summary>
public sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => "hashed:" + password;

    public (bool Verified, bool NeedsRehash) Verify(string hash, string password) => (hash == Hash(password), false);
}

/// <summary>Deterministic token service: generated tokens are numbered, hashes are prefixed.</summary>
public sealed class FakeTokenService : ITokenService
{
    private int counter;

    public (string Token, DateTime ExpiresAt) CreateAccessToken(User user) => ($"access-{user.Id}", DateTime.UtcNow.AddMinutes(15));

    public string GenerateSecureToken() => $"token-{++counter}";

    public string Hash(string token) => "sha256:" + token;
}
