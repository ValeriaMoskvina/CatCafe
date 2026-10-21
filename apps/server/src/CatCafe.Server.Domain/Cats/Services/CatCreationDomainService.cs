using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Errors;

namespace CatCafe.Server.Domain.Cats.Services;

public class CatCreationDomainService : ICatCreationDomainService
{
    public Result<Cat> CreateCat(
        User owner,
        string name,
        Gender gender,
        CoatColor color,
        CatBreed breed,
        CatCharacter character,
        Position initialPosition)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (!owner.CanAddCat())
        {
            return Result.Failure<Cat>(UserErrors.CatLimitExceeded);
        }

        var catId = Guid.NewGuid();
        var cat = new Cat(
            id: catId,
            ownerId: owner.Id,
            name: name,
            gender: gender,
            color: color,
            breed: breed,
            character: character,
            birthday: DateTimeOffset.UtcNow,
            initialState: CatStateSnapshot.Initial(DateTimeOffset.UtcNow.AddDays(30)),
            initialPosition: initialPosition
        );

        var addResult = owner.AddCat(catId);
        if (addResult.IsFailure)
        {
            return Result.Failure<Cat>(addResult.Error);
        }

        return Result.Success(cat);
    }
}
