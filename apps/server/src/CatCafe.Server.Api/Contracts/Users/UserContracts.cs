namespace CatCafe.Server.Api.Contracts.Users;

public sealed record UserProfileResponse(
    Guid Id,
    string UserName,
    string Email,
    int ActiveCatsCount,
    int MaxCatsLimit,
    IReadOnlyCollection<Guid> CatIds
);

