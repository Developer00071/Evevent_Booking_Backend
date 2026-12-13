namespace Application.Abstractions.Caching;

/// <summary>
/// Two-level cache (in-memory + Redis when configured) with tag-based invalidation.
/// Implemented in Infrastructure on top of HybridCache.
/// </summary>
public interface ICacheService
{
    Task<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan expiration,
        IReadOnlyCollection<string> tags,
        CancellationToken cancellationToken = default);

    Task RemoveByTagAsync(string tag, CancellationToken cancellationToken = default);
}
