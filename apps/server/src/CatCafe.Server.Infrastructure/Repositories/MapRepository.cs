using CatCafe.Server.Domain.Maps;
using CatCafe.Server.Domain.Maps.Repositories;
using CatCafe.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CatCafe.Server.Infrastructure.Repositories;

public class MapRepository : IMapRepository
{
    private readonly CatCafeDbContext _dbContext;

    public MapRepository(CatCafeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Map?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Maps.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Map>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Maps.ToListAsync(cancellationToken);
    }
}

