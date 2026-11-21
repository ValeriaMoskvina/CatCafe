using CatCafe.Server.Domain.Users;
using CatCafe.Server.Domain.Users.Errors;
using Xunit;

namespace CatCafe.Server.UnitTests.Domain;

public class UserTests
{
    [Fact]
    public void CanAddCat_WhenBelowDefaultLimit_ReturnsTrue()
    {
        var user = new User(Guid.NewGuid(), "Alice", "alice@catcafe.local");

        Assert.True(user.CanAddCat());
        user.AddCat(Guid.NewGuid());
        Assert.True(user.CanAddCat());
        user.AddCat(Guid.NewGuid());
        Assert.True(user.CanAddCat());
        user.AddCat(Guid.NewGuid());
        Assert.False(user.CanAddCat());
    }

    [Fact]
    public void CanAddCat_WithCustomLimit_RespectsLimit()
    {
        var user = new User(Guid.NewGuid(), "Alice", "alice@catcafe.local");

        Assert.True(user.CanAddCat(maxAllowed: 1));
        user.AddCat(Guid.NewGuid(), maxAllowed: 1);
        Assert.False(user.CanAddCat(maxAllowed: 1));
        Assert.True(user.CanAddCat(maxAllowed: 5));
    }

    [Fact]
    public void AddCat_WhenCustomLimitReached_ReturnsCatLimitExceededError()
    {
        var user = new User(Guid.NewGuid(), "Alice", "alice@catcafe.local");
        var res1 = user.AddCat(Guid.NewGuid(), maxAllowed: 2);
        var res2 = user.AddCat(Guid.NewGuid(), maxAllowed: 2);
        var res3 = user.AddCat(Guid.NewGuid(), maxAllowed: 2);

        Assert.True(res1.IsSuccess);
        Assert.True(res2.IsSuccess);
        Assert.True(res3.IsFailure);
        Assert.Equal(UserErrors.CatLimitExceeded, res3.Error);
    }
}
