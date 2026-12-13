using Application.Abstractions.Persistence;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class UserRepository(AppDbContext dbContext) : IUserRepository
{
    private IQueryable<User> UsersWithProfiles =>
        dbContext.Users.Include(user => user.Attendee).Include(user => user.Organizer);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken) =>
        UsersWithProfiles.FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        UsersWithProfiles.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);

    public void Add(User user) => dbContext.Users.Add(user);

    public Task<RefreshToken?> GetRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.RefreshTokens
            .Include(token => token.User).ThenInclude(user => user.Attendee)
            .Include(token => token.User).ThenInclude(user => user.Organizer)
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public void AddRefreshToken(RefreshToken refreshToken) => dbContext.RefreshTokens.Add(refreshToken);

    public async Task RevokeAllRefreshTokensAsync(int userId, DateTime revokedAt, CancellationToken cancellationToken)
    {
        var active = await dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in active)
        {
            token.RevokedAt = revokedAt;
        }
    }

    public Task<UserToken?> GetUserTokenAsync(int userId, UserTokenPurpose purpose, string tokenHash, CancellationToken cancellationToken) =>
        dbContext.UserTokens.FirstOrDefaultAsync(token =>
            token.UserId == userId && token.Purpose == purpose && token.TokenHash == tokenHash && token.UsedAt == null,
            cancellationToken);

    public void AddUserToken(UserToken userToken) => dbContext.UserTokens.Add(userToken);

    public async Task InvalidateUserTokensAsync(int userId, UserTokenPurpose purpose, DateTime usedAt, CancellationToken cancellationToken)
    {
        var unused = await dbContext.UserTokens
            .Where(token => token.UserId == userId && token.Purpose == purpose && token.UsedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var token in unused)
        {
            token.UsedAt = usedAt;
        }
    }
}
