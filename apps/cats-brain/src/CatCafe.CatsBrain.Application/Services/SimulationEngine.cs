using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace CatCafe.CatsBrain.Application.Services;

public class SimulationEngine : ISimulationEngine
{
    private readonly ICatEventsPublisher _eventsPublisher;
    private readonly ILogger<SimulationEngine> _logger;
    private readonly Room _room;

    protected Room? Room => _room;

    public SimulationEngine(ICatEventsPublisher eventsPublisher, ILogger<SimulationEngine> logger)
    {
        _eventsPublisher = eventsPublisher;
        _logger = logger;
        _room = null!;
    }

    public Task HandleCatCreatedAsync(CatCreatedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task HandleUserFeedAsync(UserFeedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task HandleUserPetAsync(UserPetIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task HandleCatDiedAsync(Guid catId, CancellationToken cancellationToken = default)
    {
        _room?.RemoveCat(catId);
        return Task.CompletedTask;
    }

    public Task TickAsync(DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
