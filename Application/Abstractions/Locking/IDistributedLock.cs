namespace Application.Abstractions.Locking;

/// <summary>
/// Lock shared by all API instances (Redis when configured, in-process otherwise).
/// Used so that background jobs run on one instance at a time.
/// </summary>
public interface IDistributedLock
{
    /// <summary>Returns a handle that releases the lock when disposed, or null if another instance holds it.</summary>
    Task<IAsyncDisposable?> TryAcquireAsync(string resource, TimeSpan expiry, CancellationToken cancellationToken = default);
}
