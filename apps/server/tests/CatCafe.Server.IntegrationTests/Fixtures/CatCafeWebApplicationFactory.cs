using System.Net.Http.Headers;
using CatCafe.Server.Application.Common.Security;
using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Repositories;
using CatCafe.Server.Infrastructure.Messaging;
using CatCafe.Server.Infrastructure.Messaging.Consumers;
using CatCafe.Server.Infrastructure.Persistence;
using CatCafe.Server.Infrastructure.Persistence.Outbox;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CatCafe.Server.IntegrationTests.Fixtures;

public class SqliteTestModelCustomizer : ModelCustomizer
{
    public SqliteTestModelCustomizer(ModelCustomizerDependencies dependencies)
        : base(dependencies)
    {
    }

    public override void Customize(ModelBuilder modelBuilder, DbContext context)
    {
        base.Customize(modelBuilder, context);

        modelBuilder.Entity<User>(b =>
        {
            b.Property(u => u.Version)
                .HasDefaultValue(0u)
                .ValueGeneratedOnAdd();
        });

        modelBuilder.Entity<Cat>(b =>
        {
            b.Property<uint>("xmin")
                .HasDefaultValue(0u)
                .ValueGeneratedOnAdd();
        });

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTimeOffset))
                {
                    property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTimeOffset, long>(
                        v => v.UtcTicks,
                        v => new DateTimeOffset(v, TimeSpan.Zero)));
                }
            }
        }
    }
}

public class TestUserRepository : IUserRepository
{
    private readonly CatCafeDbContext _dbContext;

    public TestUserRepository(CatCafeDbContext dbContext)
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
        var cats = await _dbContext.Cats
            .Where(c => c.OwnerId == user.Id)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var catIds = cats
            .Where(c => c.State.Health > 0 && (c.State.DeathTime == default || c.State.DeathTime > now))
            .Select(c => c.Id)
            .ToList();

        user.LoadCatIds(catIds);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _dbContext.Users.AddAsync(user, cancellationToken);
    }

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _dbContext.Users.Update(user);
        return Task.CompletedTask;
    }
}

public class CatCafeWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _sqliteConnection;

    public CatCafeWebApplicationFactory()
    {
        _sqliteConnection = new SqliteConnection("DataSource=:memory:");
        _sqliteConnection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:SecretKey", "CatCafeSuperSecretKeyForJwtSigning1234567890!");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "",
                ["Jwt:SecretKey"] = "CatCafeSuperSecretKeyForJwtSigning1234567890!",
                ["Jwt:Issuer"] = "CatCafeServer",
                ["Jwt:Audience"] = "CatCafeClient"
            });
        });

        builder.ConfigureServices(services =>
        {

            var dbContextDescriptors = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<CatCafeDbContext>) ||
                d.ServiceType == typeof(CatCafeDbContext)).ToList();

            foreach (var descriptor in dbContextDescriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<CatCafeDbContext>((sp, options) =>
            {
                var interceptor = sp.GetRequiredService<OutboxSaveChangesInterceptor>();
                options.UseSqlite(_sqliteConnection);
                options.AddInterceptors(interceptor);
                options.ReplaceService<IModelCustomizer, SqliteTestModelCustomizer>();
            });

            var userRepoDescriptors = services.Where(d => d.ServiceType == typeof(IUserRepository)).ToList();
            foreach (var descriptor in userRepoDescriptors)
            {
                services.Remove(descriptor);
            }
            services.AddScoped<IUserRepository, TestUserRepository>();

            var outboxServices = services.Where(d =>
                d.ImplementationType == typeof(OutboxProcessorBackgroundService)).ToList();

            foreach (var s in outboxServices)
            {
                services.Remove(s);
            }

            var massTransitDescriptors = services.Where(d =>
                (d.ServiceType.Namespace != null && d.ServiceType.Namespace.StartsWith("MassTransit", StringComparison.OrdinalIgnoreCase)) ||
                (d.ImplementationType != null && d.ImplementationType.Namespace != null && d.ImplementationType.Namespace.StartsWith("MassTransit", StringComparison.OrdinalIgnoreCase)) ||
                (d.ServiceType == typeof(Microsoft.Extensions.Hosting.IHostedService) &&
                 (d.ImplementationType?.FullName?.Contains("MassTransit") == true ||
                  d.ImplementationFactory?.Method.ReturnType.FullName?.Contains("MassTransit") == true))).ToList();

            foreach (var descriptor in massTransitDescriptors)
            {
                services.Remove(descriptor);
            }

            services.AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<CatTrajectoryChangedConsumer>();
                x.AddConsumer<CatActionChangedConsumer>();
                x.AddConsumer<CatStateUpdatedConsumer>();
                x.AddConsumer<CatDiedConsumer>();

                x.UsingInMemory((context, cfg) =>
                {
                    cfg.ConfigureEndpoints(context);
                });
            });
        });
    }

    public HttpClient CreateAuthenticatedClient(Guid userId, string email = "testuser@example.com", string username = "testuser")
    {
        var client = CreateClient();
        var tokenService = Services.GetRequiredService<ITokenService>();
        var token = tokenService.GenerateToken(userId, email, username);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _sqliteConnection.Dispose();
        }
    }
}
