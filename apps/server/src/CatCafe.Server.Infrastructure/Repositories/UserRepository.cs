using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Repositories;
using CatCafe.Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CatCafe.Server.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly CatCafeDbContext _dbContext;

    public UserRepository(CatCafeDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user != null)
        {
            await PopulateCatIdsAsync(user, cancellationToken);
        }
        return user;
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        if (user != null)
        {
            await PopulateCatIdsAsync(user, cancellationToken);
        }
        return user;
    }

    private async Task PopulateCatIdsAsync(User user, CancellationToken cancellationToken)
    {
        var catIds = await _dbContext.Cats
            .Where(c => c.OwnerId == user.Id && c.State.Health > 0 && (c.State.DeathTime == default || c.State.DeathTime > DateTimeOffset.UtcNow))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);
        user.LoadCatIds(catIds);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _dbContext.Users.AddAsync(user, cancellationToken);
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        var entry = _dbContext.Entry(user);
        if (entry.State == EntityState.Detached)
        {
            _dbContext.Users.Attach(user);
        }

        entry.State = EntityState.Modified;
        entry.Property(u => u.Version).IsModified = false;

        return Task.CompletedTask;
    }
}
