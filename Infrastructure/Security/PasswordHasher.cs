using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using IPasswordHasher = Application.Abstractions.Security.IPasswordHasher;

namespace Infrastructure.Security;

/// <summary>
/// ASP.NET Core Identity password hasher: PBKDF2 with HMAC-SHA512, random salt and 100 000 iterations.
/// Supports transparent rehashing when the parameters are upgraded.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private static readonly User HashContext = new();
    private readonly PasswordHasher<User> hasher = new();

    public string Hash(string password) => hasher.HashPassword(HashContext, password);

    public (bool Verified, bool NeedsRehash) Verify(string hash, string password)
    {
        var result = hasher.VerifyHashedPassword(HashContext, hash, password);
        return (result != PasswordVerificationResult.Failed, result == PasswordVerificationResult.SuccessRehashNeeded);
    }
}
