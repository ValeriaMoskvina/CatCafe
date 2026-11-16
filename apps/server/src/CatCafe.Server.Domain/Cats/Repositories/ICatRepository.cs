namespace CatCafe.Server.Domain.Cats.Repositories;

public interface ICatRepository
{
    Task<Cat?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Cat>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Cat>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Cat>> GetActiveCatsAsync(int? limit = null, int? offset = null, CancellationToken cancellationToken = default);
    Task<int> CountByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default);
    Task AddAsync(Cat cat, CancellationToken cancellationToken = default);
    Task UpdateAsync(Cat cat, CancellationToken cancellationToken = default);
}

