namespace Domain.Entities;

/// <summary>
/// Long-lived token used to obtain new access tokens. Only its SHA-256 hash is stored.
/// Every refresh revokes the old token and issues a new one (rotation).
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string TokenHash { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? ReplacedByTokenHash { get; set; }

    /// <summary>Concurrency token: two parallel refreshes with the same token cannot both succeed.</summary>
    public uint Version { get; set; }

    public User User { get; set; } = null!;

    public bool IsActive(DateTime utcNow) => RevokedAt is null && ExpiresAt > utcNow;
}
