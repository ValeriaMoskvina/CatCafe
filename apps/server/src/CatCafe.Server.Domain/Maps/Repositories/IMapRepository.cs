namespace CatCafe.Server.Domain.Maps.Repositories;

public interface IMapRepository
{
    Task<Map?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Map>> GetAllAsync(CancellationToken cancellationToken = default);
}

