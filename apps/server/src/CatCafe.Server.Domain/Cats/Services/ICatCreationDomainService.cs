using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users;

namespace CatCafe.Server.Domain.Cats.Services;

public interface ICatCreationDomainService
{
    Result<Cat> CreateCat(
        User owner,
        string name,
        Gender gender,
        CoatColor color,
        CatBreed breed,
        CatCharacter character,
        CatCoefficients? coefficients = null,
        Position? initialPosition = null,
        int maxCatsAllowed = User.MaxCatsAllowed);
}
