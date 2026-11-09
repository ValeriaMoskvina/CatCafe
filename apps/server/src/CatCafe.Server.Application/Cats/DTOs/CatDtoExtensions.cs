using CatCafe.Server.Domain.Cats;

namespace CatCafe.Server.Application.Cats.DTOs;

public static class CatDtoExtensions
{
    public static CatDto ToDto(this Cat cat)
    {
        return new CatDto(
            cat.Id,
            cat.OwnerId,
            cat.Name,
            cat.Gender.ToString(),
            cat.Breed.ToString(),
            cat.Color.ToString(),
            cat.Character.Type.ToString(),
            cat.Coefficients,
            new CatStateDto(cat.State.Health, cat.State.Hunger, cat.State.Happiness, cat.State.DeathTime),
            new CatMovementDto(
                cat.Movement.MovementVersion,
                cat.Movement.Action.ToString(),
                cat.Movement.StartPosition,
                cat.Movement.TargetPosition,
                cat.Movement.Speed,
                cat.Movement.StartedAt),
            cat.IsAlive
        );
    }
}
