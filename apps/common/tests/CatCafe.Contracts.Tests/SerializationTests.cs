using System.Text.Json;
using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;

namespace CatCafe.Contracts.Tests;

public class SerializationTests
{
    private static readonly JsonSerializerOptions JsonOptions = ContractsJsonSerializerOptions.Default;

    [Fact]
    public void CatCreatedIntegrationEvent_RoundtripSerialization_PreservesValues()
    {
        var original = new CatCreatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: Guid.NewGuid(),
            OwnerId: Guid.NewGuid(),
            Name: "Барсик",
            Breed: "British",
            CoatColor: "Grey",
            Gender: "Male",
            Character: "Aggressive",
            Coefficients: new CatCoefficientsDto(0.7f, 1.0f, 1.2f),
            InitialPosition: new PositionDto(10.0f, 10.0f),
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatCreatedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.CatId, deserialized.CatId);
        Assert.Equal(original.OwnerId, deserialized.OwnerId);
        Assert.Equal(original.Name, deserialized.Name);
        Assert.Equal(original.Breed, deserialized.Breed);
        Assert.Equal(original.CoatColor, deserialized.CoatColor);
        Assert.Equal(original.Gender, deserialized.Gender);
        Assert.Equal(original.Character, deserialized.Character);
        Assert.Equal(original.Coefficients, deserialized.Coefficients);
        Assert.Equal(original.InitialPosition, deserialized.InitialPosition);
        Assert.Equal(original.OccurredOn, deserialized.OccurredOn);
    }

    [Fact]
    public void CatCreatedIntegrationEvent_DeserializesFromDocumentationJson()
    {
        var json = """
        {
          "eventId": "b3f1c841-7649-4702-8610-827401d51a66",
          "catId": "7c9e6679-7425-40de-944b-e07fc1f90ae7",
          "ownerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
          "name": "Барсик",
          "breed": "British",
          "coatColor": "Grey",
          "gender": "Male",
          "character": "Aggressive",
          "coefficients": {
            "tactility": 0.7,
            "happiness": 1.0,
            "satiety": 1.2
          },
          "initialPosition": {
            "x": 10.0,
            "y": 10.0
          },
          "occurredOn": "2026-11-09T12:00:00Z"
        }
        """;

        var evt = JsonSerializer.Deserialize<CatCreatedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(evt);
        Assert.Equal(Guid.Parse("b3f1c841-7649-4702-8610-827401d51a66"), evt.EventId);
        Assert.Equal(Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7"), evt.CatId);
        Assert.Equal(Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"), evt.OwnerId);
        Assert.Equal("Барсик", evt.Name);
        Assert.Equal("British", evt.Breed);
        Assert.Equal("Grey", evt.CoatColor);
        Assert.Equal("Male", evt.Gender);
        Assert.Equal("Aggressive", evt.Character);
        Assert.Equal(0.7f, evt.Coefficients.Tactility);
        Assert.Equal(1.0f, evt.Coefficients.Happiness);
        Assert.Equal(1.2f, evt.Coefficients.Satiety);
        Assert.Equal(10.0f, evt.InitialPosition.X);
        Assert.Equal(10.0f, evt.InitialPosition.Y);
        Assert.Equal(DateTimeOffset.Parse("2026-11-09T12:00:00Z"), evt.OccurredOn);
    }

    [Fact]
    public void CatFedIntegrationEvent_RoundtripSerialization_PreservesValues()
    {
        var original = new CatFedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: Guid.NewGuid(),
            UserId: Guid.NewGuid(),
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatFedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.CatId, deserialized.CatId);
        Assert.Equal(original.UserId, deserialized.UserId);
        Assert.Equal(original.OccurredOn, deserialized.OccurredOn);
    }

    [Fact]
    public void CatPettedIntegrationEvent_RoundtripSerialization_PreservesValues()
    {
        var original = new CatPettedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: Guid.NewGuid(),
            UserId: Guid.NewGuid(),
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatPettedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.CatId, deserialized.CatId);
        Assert.Equal(original.UserId, deserialized.UserId);
        Assert.Equal(original.OccurredOn, deserialized.OccurredOn);
    }

    [Fact]
    public void CatTrajectoryChangedIntegrationEvent_RoundtripSerialization_PreservesValues()
    {
        var original = new CatTrajectoryChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: Guid.NewGuid(),
            MovementVersion: 42,
            Action: "Walk",
            StartPosition: new PositionDto(10.0f, 15.0f),
            TargetPosition: new PositionDto(50.0f, 60.0f),
            Speed: 2.2f,
            StartedAt: DateTimeOffset.UtcNow,
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatTrajectoryChangedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.CatId, deserialized.CatId);
        Assert.Equal(original.MovementVersion, deserialized.MovementVersion);
        Assert.Equal(original.Action, deserialized.Action);
        Assert.Equal(original.StartPosition, deserialized.StartPosition);
        Assert.Equal(original.TargetPosition, deserialized.TargetPosition);
        Assert.Equal(original.Speed, deserialized.Speed);
        Assert.Equal(original.StartedAt, deserialized.StartedAt);
        Assert.Equal(original.OccurredOn, deserialized.OccurredOn);
    }

    [Fact]
    public void CatActionChangedIntegrationEvent_RoundtripSerialization_PreservesValues()
    {
        var original = new CatActionChangedIntegrationEvent(
            EventId: Guid.NewGuid(),
            ActionId: Guid.NewGuid(),
            EncounterId: "enc-12345",
            ActorCatId: Guid.NewGuid(),
            TargetCatId: Guid.NewGuid(),
            Action: "Fight",
            MovementVersion: 10,
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatActionChangedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.ActionId, deserialized.ActionId);
        Assert.Equal(original.EncounterId, deserialized.EncounterId);
        Assert.Equal(original.ActorCatId, deserialized.ActorCatId);
        Assert.Equal(original.TargetCatId, deserialized.TargetCatId);
        Assert.Equal(original.Action, deserialized.Action);
        Assert.Equal(original.MovementVersion, deserialized.MovementVersion);
        Assert.Equal(original.OccurredOn, deserialized.OccurredOn);
    }

    [Fact]
    public void CatVitalsEffectIntegrationEvent_RoundtripSerialization_PreservesValues()
    {
        var original = new CatVitalsEffectIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: Guid.NewGuid(),
            ActionId: Guid.NewGuid(),
            Reason: "FightDamage",
            DeltaHealth: -10,
            DeltaHunger: 0,
            DeltaHappiness: -20,
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatVitalsEffectIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.CatId, deserialized.CatId);
        Assert.Equal(original.ActionId, deserialized.ActionId);
        Assert.Equal(original.Reason, deserialized.Reason);
        Assert.Equal(original.DeltaHealth, deserialized.DeltaHealth);
        Assert.Equal(original.DeltaHunger, deserialized.DeltaHunger);
        Assert.Equal(original.DeltaHappiness, deserialized.DeltaHappiness);
        Assert.Equal(original.OccurredOn, deserialized.OccurredOn);
    }

    [Fact]
    public void CatStateUpdatedIntegrationEvent_RoundtripSerialization_PreservesValues()
    {
        var original = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: Guid.NewGuid(),
            Health: 85,
            Hunger: 40,
            Happiness: 70,
            Energy: 90,
            DeathTime: DateTimeOffset.UtcNow.AddHours(2),
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatStateUpdatedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.CatId, deserialized.CatId);
        Assert.Equal(original.Health, deserialized.Health);
        Assert.Equal(original.Hunger, deserialized.Hunger);
        Assert.Equal(original.Happiness, deserialized.Happiness);
        Assert.Equal(original.Energy, deserialized.Energy);
        Assert.Equal(original.DeathTime, deserialized.DeathTime);
        Assert.Equal(original.OccurredOn, deserialized.OccurredOn);
    }

    [Fact]
    public void CatStateUpdatedIntegrationEvent_NullDeathTime_RoundtripSerialization()
    {
        var original = new CatStateUpdatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: Guid.NewGuid(),
            Health: 100,
            Hunger: 0,
            Happiness: 100,
            Energy: 100,
            DeathTime: null,
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatStateUpdatedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Null(deserialized.DeathTime);
    }

    [Fact]
    public void CatDiedIntegrationEvent_RoundtripSerialization_PreservesValues()
    {
        var original = new CatDiedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: Guid.NewGuid(),
            DeathTime: DateTimeOffset.UtcNow,
            DeathReason: "Depression",
            OccurredOn: DateTimeOffset.UtcNow
        );

        var json = JsonSerializer.Serialize(original, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<CatDiedIntegrationEvent>(json, JsonOptions);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized.EventId);
        Assert.Equal(original.CatId, deserialized.CatId);
        Assert.Equal(original.DeathTime, deserialized.DeathTime);
        Assert.Equal(original.DeathReason, deserialized.DeathReason);
        Assert.Equal(original.OccurredOn, deserialized.OccurredOn);
    }

    [Fact]
    public void DtoModels_RoundtripSerialization_PreservesValues()
    {
        var pos = new PositionDto(12.5f, 34.8f);
        var posJson = JsonSerializer.Serialize(pos, JsonOptions);
        var posDeserialized = JsonSerializer.Deserialize<PositionDto>(posJson, JsonOptions);
        Assert.Equal(pos, posDeserialized);

        var coeffs = new CatCoefficientsDto(1.2f, 0.8f, 1.5f);
        var coeffsJson = JsonSerializer.Serialize(coeffs, JsonOptions);
        var coeffsDeserialized = JsonSerializer.Deserialize<CatCoefficientsDto>(coeffsJson, JsonOptions);
        Assert.Equal(coeffs, coeffsDeserialized);

        var character = new CatCharacterDto("Aggressive", "Агрессивный");
        var characterJson = JsonSerializer.Serialize(character, JsonOptions);
        var characterDeserialized = JsonSerializer.Deserialize<CatCharacterDto>(characterJson, JsonOptions);
        Assert.Equal(character, characterDeserialized);

        var movement = new CatMovementDto(12, "Walk", pos, new PositionDto(100f, 200f), 2.5f, DateTimeOffset.UtcNow);
        var movementJson = JsonSerializer.Serialize(movement, JsonOptions);
        var movementDeserialized = JsonSerializer.Deserialize<CatMovementDto>(movementJson, JsonOptions);
        Assert.Equal(movement, movementDeserialized);
    }
}
