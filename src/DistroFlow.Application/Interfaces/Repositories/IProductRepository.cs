using DistroFlow.Domain.Entities;

namespace DistroFlow.Application.Interfaces.Repositories;

public interface IProductRepository
{
    void Add(Product product);

    Task<IReadOnlyList<Product>> ListAsync(CancellationToken cancellationToken = default);

    // Tracked, for changes saved with IUnitOfWork.
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default);
}
