using Application.Abstractions.Caching;

namespace Application.UnitTests.Fakes;

/// <summary>Cache that always calls the factory and records invalidated tags.</summary>
public sealed class PassThroughCache : ICacheService
{
    public List<string> RemovedTags { get; } = [];

    public Task<T> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan expiration,
        IReadOnlyCollection<string> tags, CancellationToken cancellationToken = default) => factory(cancellationToken);

    public Task RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        RemovedTags.Add(tag);
        return Task.CompletedTask;
    }
}
