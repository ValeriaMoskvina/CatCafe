using CatCafe.CatsBrain.Application.Contracts;
using CatCafe.CatsBrain.Application.Ports;
using CatCafe.CatsBrain.Domain.Enums;
using CatCafe.CatsBrain.Domain.ValueObjects;
using CatCafe.CatsBrain.Infrastructure;
using CatCafe.CatsBrain.Tests.Fixtures;
using CatCafe.Contracts;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace CatCafe.CatsBrain.Tests.Messaging;

[Collection("CatsBrainRabbitMq")]
public class BrainConsumersTests
{
    private readonly CatsBrainRabbitMqFixture _fixture;

    public BrainConsumersTests(CatsBrainRabbitMqFixture fixture)
    {
        _fixture = fixture;
    }

    private ServiceProvider BuildBrainServiceProvider(ISimulationEngine simulationEngine, string queueName)
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RabbitMq:HostName"] = _fixture.HostName,
                ["RabbitMq:Port"] = _fixture.Port.ToString(),
                ["RabbitMq:UserName"] = _fixture.UserName,
                ["RabbitMq:Password"] = _fixture.Password,
                ["RabbitMq:VirtualHost"] = "/",
                ["RabbitMq:ExchangeName"] = "catcafe.events",
                ["RabbitMq:QueueName"] = queueName
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(simulationEngine);
        services.AddInfrastructure(config);
        return services.BuildServiceProvider(true);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow.Add(timeout);
        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return;
            }
            await Task.Delay(50);
        }
    }

    [Fact]
    public async Task CatCreatedBrainConsumer_Should_ConsumeFromRealRabbitMq_AndCallEngine()
    {
        CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent? captured = null;
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleCatCreatedAsync(It.IsAny<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent, CancellationToken>((e, _) => captured = e)
            .Returns(Task.CompletedTask);

        await using var provider = BuildBrainServiceProvider(simulationEngineMock.Object, $"cats-brain.events.{Guid.NewGuid():N}");
        var busControl = provider.GetRequiredService<IBusControl>();
        await busControl.StartAsync();

        try
        {
            var catId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var occurredOn = DateTimeOffset.UtcNow;
            var message = new CatCafe.Contracts.Events.CatCreatedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                ownerId,
                "Barsik",
                "British",
                "Gray",
                "Male",
                "Friendly",
                new CatCoefficientsDto(1.5f, 1.2f, 0.8f),
                new PositionDto(10.0f, 10.0f),
                occurredOn
            );

            await _fixture.PublishToTopicAsync(message, EventRoutingKeys.CatCreated);

            await WaitUntilAsync(() => captured != null, TimeSpan.FromSeconds(10));

            captured.Should().NotBeNull();
            captured!.CatId.Should().Be(catId);
            captured.OwnerId.Should().Be(ownerId);
            captured.Name.Should().Be("Barsik");
            captured.Character.Should().Be(CatCharacter.Friendly);
            captured.Coefficients.Tactility.Should().BeApproximately(1.5, 0.01);
            captured.InitialPosition.X.Should().BeApproximately(10.0, 0.01);
        }
        finally
        {
            await busControl.StopAsync();
        }
    }

    [Fact]
    public async Task CatCreatedBrainConsumer_Should_Use_Defaults_When_Optional_Fields_Are_Null()
    {
        CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent? captured = null;
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleCatCreatedAsync(It.IsAny<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<CatCafe.CatsBrain.Application.Contracts.CatCreatedIntegrationEvent, CancellationToken>((e, _) => captured = e)
            .Returns(Task.CompletedTask);

        await using var provider = BuildBrainServiceProvider(simulationEngineMock.Object, $"cats-brain.events.{Guid.NewGuid():N}");
        var busControl = provider.GetRequiredService<IBusControl>();
        await busControl.StartAsync();

        try
        {
            var catId = Guid.NewGuid();
            var ownerId = Guid.NewGuid();
            var message = new CatCafe.Contracts.Events.CatCreatedIntegrationEvent(
                Guid.NewGuid(),
                catId,
                ownerId,
                "Murka",
                "Siamese",
                "White",
                "Female",
                "UnknownCharacter",
                null!,
                null!,
                DateTimeOffset.UtcNow
            );

            await _fixture.PublishToTopicAsync(message, EventRoutingKeys.CatCreated);

            await WaitUntilAsync(() => captured != null, TimeSpan.FromSeconds(10));

            captured.Should().NotBeNull();
            captured!.CatId.Should().Be(catId);
            captured.Character.Should().Be(CatCharacter.Normal);
            captured.Coefficients.Should().Be(CatCoefficients.Default);
            captured.InitialPosition.Should().Be(Position.DefaultStart);
        }
        finally
        {
            await busControl.StopAsync();
        }
    }

    [Fact]
    public async Task CatPettedBrainConsumer_Should_ConsumeFromRealRabbitMq_AndCallHandleUserPetAsync()
    {
        UserPetIntegrationEvent? captured = null;
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleUserPetAsync(It.IsAny<UserPetIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<UserPetIntegrationEvent, CancellationToken>((e, _) => captured = e)
            .Returns(Task.CompletedTask);

        await using var provider = BuildBrainServiceProvider(simulationEngineMock.Object, $"cats-brain.events.{Guid.NewGuid():N}");
        var busControl = provider.GetRequiredService<IBusControl>();
        await busControl.StartAsync();

        try
        {
            var catId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var occurredOn = DateTimeOffset.UtcNow;
            var message = new CatPettedIntegrationEvent(Guid.NewGuid(), catId, userId, occurredOn);

            await _fixture.PublishToTopicAsync(message, EventRoutingKeys.CatPetted);

            await WaitUntilAsync(() => captured != null, TimeSpan.FromSeconds(10));

            captured.Should().NotBeNull();
            captured!.CatId.Should().Be(catId);
            captured.UserId.Should().Be(userId);
        }
        finally
        {
            await busControl.StopAsync();
        }
    }

    [Fact]
    public async Task CatDiedBrainConsumer_Should_ConsumeFromRealRabbitMq_AndCallHandleCatDiedAsync()
    {
        Guid? capturedCatId = null;
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleCatDiedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback<Guid, CancellationToken>((id, _) => capturedCatId = id)
            .Returns(Task.CompletedTask);

        await using var provider = BuildBrainServiceProvider(simulationEngineMock.Object, $"cats-brain.events.{Guid.NewGuid():N}");
        var busControl = provider.GetRequiredService<IBusControl>();
        await busControl.StartAsync();

        try
        {
            var catId = Guid.NewGuid();
            var occurredOn = DateTimeOffset.UtcNow;
            var message = new CatDiedIntegrationEvent(Guid.NewGuid(), catId, occurredOn, "Starvation", occurredOn);

            await _fixture.PublishToTopicAsync(message, EventRoutingKeys.CatDied);

            await WaitUntilAsync(() => capturedCatId.HasValue, TimeSpan.FromSeconds(10));

            capturedCatId.Should().Be(catId);
        }
        finally
        {
            await busControl.StopAsync();
        }
    }

    [Fact]
    public async Task CatFedBrainConsumer_Should_ConsumeFromRealRabbitMq_AndCallHandleUserFeedAsync()
    {
        UserFeedIntegrationEvent? captured = null;
        var simulationEngineMock = new Mock<ISimulationEngine>();
        simulationEngineMock
            .Setup(x => x.HandleUserFeedAsync(It.IsAny<UserFeedIntegrationEvent>(), It.IsAny<CancellationToken>()))
            .Callback<UserFeedIntegrationEvent, CancellationToken>((e, _) => captured = e)
            .Returns(Task.CompletedTask);

        await using var provider = BuildBrainServiceProvider(simulationEngineMock.Object, $"cats-brain.events.{Guid.NewGuid():N}");
        var busControl = provider.GetRequiredService<IBusControl>();
        await busControl.StartAsync();

        try
        {
            var catId = Guid.NewGuid();
            var userId = Guid.NewGuid();
            var occurredOn = DateTimeOffset.UtcNow;
            var message = new CatFedIntegrationEvent(Guid.NewGuid(), catId, userId, occurredOn);

            await _fixture.PublishToTopicAsync(message, EventRoutingKeys.CatFed);

            await WaitUntilAsync(() => captured != null, TimeSpan.FromSeconds(10));

            captured.Should().NotBeNull();
            captured!.CatId.Should().Be(catId);
            captured.UserId.Should().Be(userId);
        }
        finally
        {
            await busControl.StopAsync();
        }
    }
}
