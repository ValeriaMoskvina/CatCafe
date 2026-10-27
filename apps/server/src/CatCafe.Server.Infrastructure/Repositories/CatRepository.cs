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

