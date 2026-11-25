using CatCafe.Server.Domain.Common;
using CatCafe.Server.Infrastructure.Persistence;

namespace CatCafe.Server.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly CatCafeDbContext _dbContext;

    public UnitOfWork(CatCafeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }

    public void ClearTracking()
    {
        _dbContext.ChangeTracker.Clear();
    }
}

