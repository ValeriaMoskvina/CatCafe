using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users.Errors;

namespace CatCafe.Server.Domain.Users;

public class User : AggregateRoot<Guid>
{
    public const int MaxCatsAllowed = 3;
    private readonly List<Guid> _catIds = new();

    public string UserName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public IReadOnlyCollection<Guid> CatIds => _catIds.AsReadOnly();

    public User(Guid id, string userName, string email) : base(id)
    {
        UserName = !string.IsNullOrWhiteSpace(userName) 
            ? userName 
            : throw new ArgumentException("UserName cannot be empty.", nameof(userName));
        Email = !string.IsNullOrWhiteSpace(email) 
            ? email 
            : throw new ArgumentException("Email cannot be empty.", nameof(email));
    }

    public bool CanAddCat() => _catIds.Count < MaxCatsAllowed;

    public Result AddCat(Guid catId)
    {
        if (!CanAddCat())
        {
            return Result.Failure(UserErrors.CatLimitExceeded);
        }

        if (!_catIds.Contains(catId))
        {
            _catIds.Add(catId);
        }

        return Result.Success();
    }

    public void RemoveCat(Guid catId)
    {
        _catIds.Remove(catId);
    }
}
