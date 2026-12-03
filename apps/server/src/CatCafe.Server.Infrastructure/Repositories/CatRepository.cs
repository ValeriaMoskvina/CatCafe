using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Repositories;
using CatCafe.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CatCafe.Server.Infrastructure.Repositories;

public class CatRepository : ICatRepository
{
    private readonly CatCafeDbContext _dbContext;

    public CatRepository(CatCafeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Cat?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Cats.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Cat>> GetByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Cats
            .Where(c => c.OwnerId == ownerId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Cat>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Cats.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Cat>> GetActiveCatsAsync(int? limit = null, int? offset = null, CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        IQueryable<Cat> query = _dbContext.Cats
            .AsNoTracking()
            .Where(c => c.State.Health > 0 && (c.State.DeathTime == default || c.State.DeathTime > now))
            .OrderBy(c => c.Id);

        if (offset.HasValue && offset.Value > 0)
        {
            query = query.Skip(offset.Value);
        }

        if (limit.HasValue && limit.Value > 0)
        {
            query = query.Take(limit.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<int> CountByOwnerIdAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Cats.CountAsync(c => c.OwnerId == ownerId, cancellationToken);
    }

    public async Task AddAsync(Cat cat, CancellationToken cancellationToken = default)
    {
        await _dbContext.Cats.AddAsync(cat, cancellationToken);
    }

    public Task UpdateAsync(Cat cat, CancellationToken cancellationToken = default)
    {
        _dbContext.Cats.Update(cat);
        return Task.CompletedTask;
    }
}

