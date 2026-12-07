using RabbitMQ.Client;

namespace CatCafe.CatsWorker.Host.HealthChecks;

public sealed class RabbitMqHealthCheckConnectionProvider : IAsyncDisposable
{
    private readonly ConnectionFactory _factory;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private IConnection? _connection;

    public RabbitMqHealthCheckConnectionProvider(
        string hostName,
        int port,
        string virtualHost,
        string userName,
        string password)
    {
        _factory = new ConnectionFactory
        {
            HostName = hostName,
            Port = port,
            VirtualHost = virtualHost,
            UserName = userName,
            Password = password,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };
    }

    public async Task<IConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is { IsOpen: true })
        {
            return _connection;
        }

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            if (_connection is { IsOpen: true })
            {
                return _connection;
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }

            _connection = await _factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }

        _semaphore.Dispose();
    }
}
