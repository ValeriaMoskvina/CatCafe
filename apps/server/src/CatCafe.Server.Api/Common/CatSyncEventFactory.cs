using CatCafe.Contracts.Events;
using CatCafe.Contracts.Models;
using CatCafe.Server.Domain.Cats;

namespace CatCafe.Server.Api.Common;


public static class CatSyncEventFactory
{
    public static CatCreatedIntegrationEvent Create(Cat cat)
    {
        ArgumentNullException.ThrowIfNull(cat);

        return new CatCreatedIntegrationEvent(
            EventId: Guid.NewGuid(),
            CatId: cat.Id,
            OwnerId: cat.OwnerId,
            Name: cat.Name,
            Breed: cat.Breed.ToString(),
            CoatColor: cat.Color.ToString(),
            Gender: cat.Gender.ToString(),
            Character: cat.Character.Type.ToString(),
            Coefficients: new CatCoefficientsDto(
                cat.Coefficients.Tactility,
                cat.Coefficients.Happiness,
                cat.Coefficients.Satiety),
            InitialPosition: new PositionDto(
                cat.CurrentPosition.X,
                cat.CurrentPosition.Y),
            OccurredOn: DateTimeOffset.UtcNow,
            Health: cat.State.Health,
            Hunger: cat.State.Hunger,
            Happiness: cat.State.Happiness,
            DeathTime: cat.State.DeathTime == default ? null : cat.State.DeathTime);
    }
}
