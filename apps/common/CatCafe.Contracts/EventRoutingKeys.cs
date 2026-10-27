namespace CatCafe.Contracts;

public static class EventRoutingKeys
{
    public const string CatCreated = "cat.created";
    public const string CatFed = "cat.interaction.fed";
    public const string CatPetted = "cat.interaction.petted";
    public const string CatTrajectoryChanged = "cat.movement.trajectory-changed";
    public const string CatActionChanged = "cat.movement.action-changed";
    public const string CatVitalsEffect = "cat.vitals.effect";
    public const string CatStateUpdated = "cat.state.updated";
    public const string CatDied = "cat.died";
}
