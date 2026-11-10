namespace CatCafe.Server.Application.Common.Models;

public sealed record CatActionDto(
    Guid ActionId,
    string EncounterId,
    Guid ActorCatId,
    Guid TargetCatId,
    string Action,
    long MovementVersion)
{
    public Guid CatId => ActorCatId;
}
