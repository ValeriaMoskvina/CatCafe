using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using CatCafe.Contracts.Models;
using CatCafe.Server.Application.Common.Interfaces;
using CatCafe.Server.Application.Common.Models;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Infrastructure.Broadcasting;
using CatCafe.Server.Infrastructure.Hubs;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using CatDto = CatCafe.Server.Application.Cats.DTOs.CatDto;
using CatSummaryMovementDto = CatCafe.Server.Application.Cats.DTOs.CatMovementDto;
using CatSummaryStateDto = CatCafe.Server.Application.Cats.DTOs.CatStateDto;
using CommonStateDto = CatCafe.Server.Application.Common.Models.CatStateDto;

namespace CatCafe.Server.UnitTests.Observability;

public class SignalRTelemetryTests
{
    private static readonly ActivitySource TestActivitySource = new("CatCafe.Tests.SignalR");

    [Fact]
    public async Task BroadcastCatMovedAsync_ShouldAttachActiveActivityTraceParent_WhenMissing()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        var hubClientsMock = new Mock<IHubClients<ICafeHubClient>>();
        var clientMock = new Mock<ICafeHubClient>();
        hubClientsMock.Setup(c => c.All).Returns(clientMock.Object);

        var hubContextMock = new Mock<IHubContext<CafeHub, ICafeHubClient>>();
        hubContextMock.Setup(h => h.Clients).Returns(hubClientsMock.Object);

        var broadcaster = new SignalRCatEventsBroadcaster(hubContextMock.Object);

        using var activity = TestActivitySource.StartActivity("TestBroadcast");
        activity.Should().NotBeNull();

        var movement = new CatMovementDto(
            1,
            "Walk",
            new PositionDto(0, 0),
            new PositionDto(10, 10),
            1.5f,
            DateTimeOffset.UtcNow,
            Guid.NewGuid());

        CatMovementDto? broadcastedMovement = null;
        clientMock
            .Setup(c => c.CatMoved(It.IsAny<CatMovementDto>()))
            .Callback<CatMovementDto>(m => broadcastedMovement = m)
            .Returns(Task.CompletedTask);

        await broadcaster.BroadcastCatMovedAsync(movement);

        broadcastedMovement.Should().NotBeNull();
        broadcastedMovement!.TraceParent.Should().Be(activity!.Id);
    }

    [Fact]
    public async Task BroadcastCatMovedAsync_ShouldPreserveExistingTraceParent_WhenAlreadySet()
    {
        var hubClientsMock = new Mock<IHubClients<ICafeHubClient>>();
        var clientMock = new Mock<ICafeHubClient>();
        hubClientsMock.Setup(c => c.All).Returns(clientMock.Object);

        var hubContextMock = new Mock<IHubContext<CafeHub, ICafeHubClient>>();
        hubContextMock.Setup(h => h.Clients).Returns(hubClientsMock.Object);

        var broadcaster = new SignalRCatEventsBroadcaster(hubContextMock.Object);

        const string existingTraceParent = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
        var movement = new CatMovementDto(
            1,
            "Walk",
            new PositionDto(0, 0),
            new PositionDto(10, 10),
            1.5f,
            DateTimeOffset.UtcNow,
            Guid.NewGuid(),
            existingTraceParent);

        CatMovementDto? broadcastedMovement = null;
        clientMock
            .Setup(c => c.CatMoved(It.IsAny<CatMovementDto>()))
            .Callback<CatMovementDto>(m => broadcastedMovement = m)
            .Returns(Task.CompletedTask);

        await broadcaster.BroadcastCatMovedAsync(movement);

        broadcastedMovement.Should().NotBeNull();
        broadcastedMovement!.TraceParent.Should().Be(existingTraceParent);
    }

    [Fact]
    public void CatMovementDto_Serialization_ShouldIncludeTraceParent()
    {
        const string traceParent = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
        var movement = new CatMovementDto(
            5,
            "Eat",
            new PositionDto(1.0f, 2.0f),
            new PositionDto(3.0f, 4.0f),
            2.0f,
            DateTimeOffset.UtcNow,
            Guid.NewGuid(),
            traceParent);

        var webOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var json = JsonSerializer.Serialize(movement, webOptions);
        json.Should().Contain("traceParent");

        var deserialized = JsonSerializer.Deserialize<CatMovementDto>(json, webOptions);
        deserialized.Should().NotBeNull();
        deserialized!.TraceParent.Should().Be(traceParent);
    }

    [Fact]
    public async Task CafeHub_OnConnectedAndDisconnected_ShouldLogEvents()
    {
        var loggerMock = new Mock<ILogger<CafeHub>>();
        var hub = new CafeHub(loggerMock.Object);

        var hubCallerContextMock = new Mock<HubCallerContext>();
        hubCallerContextMock.Setup(c => c.ConnectionId).Returns("conn-123");
        hubCallerContextMock.Setup(c => c.UserIdentifier).Returns("user-456");
        hub.Context = hubCallerContextMock.Object;

        var groupManagerMock = new Mock<IGroupManager>();
        hub.Groups = groupManagerMock.Object;

        await hub.OnConnectedAsync();

        loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("conn-123")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);

        await hub.JoinCafe();
        groupManagerMock.Verify(g => g.AddToGroupAsync("conn-123", CafeHub.CafeRoomGroupName, default), Times.Once);

        await hub.LeaveCafe();
        groupManagerMock.Verify(g => g.RemoveFromGroupAsync("conn-123", CafeHub.CafeRoomGroupName, default), Times.Once);

        await hub.OnDisconnectedAsync(null);

        loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("disconnected")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public void CafeHub_ShouldRequireAuthorization()
    {
        typeof(CafeHub).GetCustomAttribute<AuthorizeAttribute>().Should().NotBeNull();
    }

    [Fact]
    public async Task BroadcastRemainingEvents_ShouldAttachActiveActivityTraceParent()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(listener);

        var hubClientsMock = new Mock<IHubClients<ICafeHubClient>>();
        var clientMock = new Mock<ICafeHubClient>();
        hubClientsMock.Setup(c => c.All).Returns(clientMock.Object);

        var hubContextMock = new Mock<IHubContext<CafeHub, ICafeHubClient>>();
        hubContextMock.Setup(h => h.Clients).Returns(hubClientsMock.Object);

        var broadcaster = new SignalRCatEventsBroadcaster(hubContextMock.Object);

        using var activity = TestActivitySource.StartActivity("TestAllEvents");
        activity.Should().NotBeNull();
        var expectedTraceParent = activity!.Id;

        CatDto? createdCat = null;
        CatActionDto? startedAction = null;
        CommonStateDto? updatedState = null;
        string? fedTraceParent = null;
        string? pettedTraceParent = null;
        string? diedTraceParent = null;

        clientMock.Setup(c => c.CatCreated(It.IsAny<CatDto>())).Callback<CatDto>(c => createdCat = c).Returns(Task.CompletedTask);
        clientMock.Setup(c => c.CatActionStarted(It.IsAny<CatActionDto>())).Callback<CatActionDto>(a => startedAction = a).Returns(Task.CompletedTask);
        clientMock.Setup(c => c.CatStateUpdated(It.IsAny<Guid>(), It.IsAny<CommonStateDto>())).Callback<Guid, CommonStateDto>((_, s) => updatedState = s).Returns(Task.CompletedTask);
        clientMock.Setup(c => c.CatFed(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string?>())).Callback<Guid, Guid, string?>((_, _, tp) => fedTraceParent = tp).Returns(Task.CompletedTask);
        clientMock.Setup(c => c.CatPetted(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string?>())).Callback<Guid, Guid, string?>((_, _, tp) => pettedTraceParent = tp).Returns(Task.CompletedTask);
        clientMock.Setup(c => c.CatDied(It.IsAny<Guid>(), It.IsAny<string?>())).Callback<Guid, string?>((_, tp) => diedTraceParent = tp).Returns(Task.CompletedTask);

        var catId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        await broadcaster.BroadcastCatCreatedAsync(new CatDto(
            catId,
            userId,
            "Barsik",
            "Male",
            "British",
            "Gray",
            "Friendly",
            CatCoefficients.Default(),
            new CatSummaryStateDto(100, 0, 100, default),
            new CatSummaryMovementDto(1, "Idle", new Position(0, 0), new Position(0, 0), 0f, DateTimeOffset.UtcNow),
            true));

        await broadcaster.BroadcastCatActionStartedAsync(new CatActionDto(Guid.NewGuid(), "enc-1", catId, Guid.Empty, "Play", 2));
        await broadcaster.BroadcastCatStateUpdatedAsync(catId, new CommonStateDto(95, 10, 90, 85, null));
        await broadcaster.BroadcastCatFedAsync(catId, userId);
        await broadcaster.BroadcastCatPettedAsync(catId, userId);
        await broadcaster.BroadcastCatDiedAsync(catId);

        createdCat!.TraceParent.Should().Be(expectedTraceParent);
        startedAction!.TraceParent.Should().Be(expectedTraceParent);
        updatedState!.TraceParent.Should().Be(expectedTraceParent);
        fedTraceParent.Should().Be(expectedTraceParent);
        pettedTraceParent.Should().Be(expectedTraceParent);
        diedTraceParent.Should().Be(expectedTraceParent);
    }

    [Fact]
    public async Task BroadcastMethods_ShouldCreateChildActivitiesLinkedToCurrentTrace()
    {
        var captured = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is "CatCafe.Tests.SignalR" or "CatCafe.Server",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a =>
            {
                if (a.Source.Name == "CatCafe.Server")
                {
                    captured.Add(a);
                }
            }
        };
        ActivitySource.AddActivityListener(listener);

        var hubClientsMock = new Mock<IHubClients<ICafeHubClient>>();
        var clientMock = new Mock<ICafeHubClient>();
        hubClientsMock.Setup(c => c.All).Returns(clientMock.Object);

        var hubContextMock = new Mock<IHubContext<CafeHub, ICafeHubClient>>();
        hubContextMock.Setup(h => h.Clients).Returns(hubClientsMock.Object);

        var broadcaster = new SignalRCatEventsBroadcaster(hubContextMock.Object);
        var catId = Guid.NewGuid();

        using var parent = TestActivitySource.StartActivity("ParentOperation");
        parent.Should().NotBeNull();

        await broadcaster.BroadcastCatStateUpdatedAsync(catId, new CommonStateDto(100, 10, 90, 100, null));
        await broadcaster.BroadcastCatDiedAsync(catId);

        captured.Should().HaveCount(2);
        captured.Select(a => a.DisplayName).Should().ContainInOrder("SignalR.Broadcast CatStateUpdated", "SignalR.Broadcast CatDied");
        captured.Should().OnlyContain(a => a.TraceId == parent!.TraceId && a.ParentSpanId == parent.SpanId);
        captured.Should().OnlyContain(a => (string?)a.GetTagItem("messaging.system") == "signalr");
    }

    [Fact]
    public async Task BroadcastCatDiedAsync_WhenHubThrows_RecordsSpanErrorAndLogsError()
    {
        Activity? stoppedActivity = null;
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "CatCafe.Server",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a => stoppedActivity = a
        };
        ActivitySource.AddActivityListener(listener);

        var hubClientsMock = new Mock<IHubClients<ICafeHubClient>>();
        var clientMock = new Mock<ICafeHubClient>();
        clientMock.Setup(c => c.CatDied(It.IsAny<Guid>(), It.IsAny<string?>())).ThrowsAsync(new InvalidOperationException("Hub failure"));
        hubClientsMock.Setup(c => c.All).Returns(clientMock.Object);

        var hubContextMock = new Mock<IHubContext<CafeHub, ICafeHubClient>>();
        hubContextMock.Setup(h => h.Clients).Returns(hubClientsMock.Object);

        var loggerMock = new Mock<ILogger<SignalRCatEventsBroadcaster>>();
        var broadcaster = new SignalRCatEventsBroadcaster(hubContextMock.Object, loggerMock.Object);

        var act = async () => await broadcaster.BroadcastCatDiedAsync(Guid.NewGuid());
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Hub failure");

        stoppedActivity.Should().NotBeNull();
        stoppedActivity!.Status.Should().Be(ActivityStatusCode.Error);
        stoppedActivity.Events.Should().Contain(e => e.Name == "exception");

        loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("CatDied")),
                It.IsAny<InvalidOperationException>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}
