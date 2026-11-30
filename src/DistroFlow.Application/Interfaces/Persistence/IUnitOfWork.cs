namespace DistroFlow.Application.Interfaces.Persistence;

// All repositories in a request share one DbContext, so one transaction covers them all.
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    // Disposing without CommitAsync rolls back.
    Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}

public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
}
