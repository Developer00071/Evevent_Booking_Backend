using Application.Abstractions.Caching;
using Microsoft.Extensions.Caching.Hybrid;

namespace Infrastructure.Caching;

/// <summary>
/// ICacheService on top of HybridCache: L1 in process memory, L2 in Redis when it is configured.
/// HybridCache also protects against cache stampede (one factory call per key at a time).
/// </summary>
public sealed class HybridCacheService(HybridCache cache) : ICacheService
{
    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan expiration,
        IReadOnlyCollection<string> tags,
        CancellationToken cancellationToken = default)
    {
        var options = new HybridCacheEntryOptions { Expiration = expiration, LocalCacheExpiration = expiration };
        return await cache.GetOrCreateAsync(
            key,
            factory,
            static (state, ct) => new ValueTask<T>(state(ct)),
            options,
            tags,
            cancellationToken);
    }

    public Task RemoveByTagAsync(string tag, CancellationToken cancellationToken = default) =>
        cache.RemoveByTagAsync(tag, cancellationToken).AsTask();
}
