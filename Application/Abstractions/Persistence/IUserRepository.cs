using Domain.Entities;
using Domain.Enums;

namespace Application.Abstractions.Persistence;

public interface IUserRepository
{
    /// <summary>Tracked user with attendee and organizer profiles.</summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>Tracked user with attendee and organizer profiles.</summary>
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);
    void Add(User user);

    /// <summary>Tracked refresh token with its user (and profiles).</summary>
    Task<RefreshToken?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);
    void AddRefreshToken(RefreshToken refreshToken);

    /// <summary>Revokes every active refresh token of the user (logout everywhere, password change, token reuse).</summary>
    Task RevokeAllRefreshTokensAsync(int userId, DateTime revokedAt, CancellationToken cancellationToken);

    /// <summary>Tracked unused one-time token of the user with the given hash and purpose.</summary>
    Task<UserToken?> GetUserTokenAsync(int userId, UserTokenPurpose purpose, string tokenHash, CancellationToken cancellationToken);
    void AddUserToken(UserToken userToken);

    /// <summary>Marks all unused tokens of this purpose as used, so only the newest link works.</summary>
    Task InvalidateUserTokensAsync(int userId, UserTokenPurpose purpose, DateTime usedAt, CancellationToken cancellationToken);
}
