namespace Application.Abstractions.Security;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>Verifies the password. <c>NeedsRehash</c> is true when the hash uses outdated parameters.</summary>
    (bool Verified, bool NeedsRehash) Verify(string hash, string password);
}
