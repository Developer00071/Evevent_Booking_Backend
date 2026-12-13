using Application.Abstractions.Locking;
using StackExchange.Redis;

namespace Infrastructure.Locking;

/// <summary>Redis lock (SET NX with expiry). The expiry protects against a crashed holder keeping the lock forever.</summary>
public sealed class RedisDistributedLock(IConnectionMultiplexer redis) : IDistributedLock
{
    public async Task<IAsyncDisposable?> TryAcquireAsync(string resource, TimeSpan expiry, CancellationToken cancellationToken = default)
    {
        var database = redis.GetDatabase();
        var key = $"eventbooking:locks:{resource}";
        var token = Guid.NewGuid().ToString("N");
        return await database.LockTakeAsync(key, token, expiry) ? new Handle(database, key, token) : null;
    }

    private sealed class Handle(IDatabase database, string key, string token) : IAsyncDisposable
    {
        // Releases only if this instance still owns the lock.
        public async ValueTask DisposeAsync() => await database.LockReleaseAsync(key, token);
    }
}
