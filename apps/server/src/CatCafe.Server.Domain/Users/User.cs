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
    public string PasswordHash { get; private set; } = string.Empty;

    public uint Version { get; private set; }

    public IReadOnlyCollection<Guid> CatIds => _catIds.AsReadOnly();

    protected User() : base(default) { }

    public User(Guid id, string userName, string email, string passwordHash = "") : base(id)
    {
        UserName = !string.IsNullOrWhiteSpace(userName)
            ? userName
            : throw new ArgumentException("UserName cannot be empty.", nameof(userName));
        Email = !string.IsNullOrWhiteSpace(email)
            ? email
            : throw new ArgumentException("Email cannot be empty.", nameof(email));
        PasswordHash = passwordHash;
    }

    public void SetPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash ?? throw new ArgumentNullException(nameof(passwordHash));
    }

    public bool CanAddCat(int maxAllowed = MaxCatsAllowed) =>
        _catIds.Count < (maxAllowed > 0 ? maxAllowed : MaxCatsAllowed);

    public Result AddCat(Guid catId, int maxAllowed = MaxCatsAllowed)
    {
        if (!CanAddCat(maxAllowed))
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

    public void LoadCatIds(IEnumerable<Guid> catIds)
    {
        _catIds.Clear();
        _catIds.AddRange(catIds);
    }
}
