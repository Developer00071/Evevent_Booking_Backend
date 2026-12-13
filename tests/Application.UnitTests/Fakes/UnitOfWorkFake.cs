using Application.Abstractions.Persistence;

namespace Application.UnitTests.Fakes;

/// <summary>Runs transactional actions immediately and counts saves.</summary>
public sealed class UnitOfWorkFake : IUnitOfWork
{
    public int SaveCount { get; private set; }

    /// <summary>Called on every save, e.g. to simulate database-generated ids.</summary>
    public Action? OnSave { get; set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        OnSave?.Invoke();
        return Task.CompletedTask;
    }

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default) =>
        action(cancellationToken);
}
