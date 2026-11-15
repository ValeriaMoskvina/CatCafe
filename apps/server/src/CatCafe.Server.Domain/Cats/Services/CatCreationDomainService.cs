using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Errors;

namespace CatCafe.Server.Domain.Cats.Services;

public class CatCreationDomainService : ICatCreationDomainService
{
    public static readonly Position DefaultEntrancePosition = new(10f, 10f);

    public Result<Cat> CreateCat(
        User owner,
        string name,
        Gender gender,
        CoatColor color,
        CatBreed breed,
        CatCharacter character,
        CatCoefficients? coefficients = null,
        Position? initialPosition = null,
        int maxCatsAllowed = User.MaxCatsAllowed)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (!owner.CanAddCat(maxCatsAllowed))
        {
            return Result.Failure<Cat>(UserErrors.CatLimitExceeded);
        }

        var catId = Guid.NewGuid();
        var spawnPosition = initialPosition ?? DefaultEntrancePosition;
        var catCoefficients = coefficients ?? CatCoefficients.Default();

        var cat = new Cat(
            id: catId,
            ownerId: owner.Id,
            name: name,
            gender: gender,
            color: color,
            breed: breed,
            character: character,
            coefficients: catCoefficients,
            birthday: DateTimeOffset.UtcNow,
            initialState: CatStateSnapshot.Initial(),
            initialPosition: spawnPosition
        );

        var addResult = owner.AddCat(catId, maxCatsAllowed);
        if (addResult.IsFailure)
        {
            return Result.Failure<Cat>(addResult.Error);
        }

        return Result.Success(cat);
    }
}
