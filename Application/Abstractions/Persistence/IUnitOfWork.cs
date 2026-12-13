namespace Application.Abstractions.Persistence;

/// <summary>Commits changes tracked by the repositories as one unit.</summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs <paramref name="action"/> in a SERIALIZABLE transaction. On a transient failure
    /// (for example a serialization conflict) the whole action is retried from scratch,
    /// so it must load everything it needs itself.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
}
