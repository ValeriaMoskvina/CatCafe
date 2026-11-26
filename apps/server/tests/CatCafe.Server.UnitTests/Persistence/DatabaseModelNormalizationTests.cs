using CatCafe.Server.Domain.Cats;
using CatCafe.Server.Domain.Cats.Enums;
using CatCafe.Server.Domain.Cats.ValueObjects;
using CatCafe.Server.Domain.Users;
using CatCafe.Server.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CatCafe.Server.UnitTests.Persistence;

public class DatabaseModelNormalizationTests
{
    private CatCafeDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<CatCafeDbContext>()
            .UseNpgsql("Host=localhost;Database=catcafe_model_test;Username=postgres;Password=postgres")
            .Options;

        return new CatCafeDbContext(options);
    }

    [Fact]
    public void UsersTable_DoesNotContainCatIdsColumn_ConformsTo1NF()
    {
        using var dbContext = CreateDbContext();
        var userEntity = dbContext.Model.FindEntityType(typeof(User));

        userEntity.Should().NotBeNull();

        userEntity!.FindProperty("cat_ids").Should().BeNull();
        userEntity.FindProperty("_catIds").Should().BeNull();
    }

    [Fact]
    public void CatsTable_DoesNotContainCharacterName_ConformsTo3NF()
    {
        using var dbContext = CreateDbContext();
        var catEntity = dbContext.Model.FindEntityType(typeof(Cat));

        catEntity.Should().NotBeNull();

        var properties = catEntity!.GetProperties().ToList();
        properties.Should().NotContain(p => p.Name == "character_name" || p.GetColumnName() == "character_name");

        var characterProp = catEntity.FindProperty(nameof(Cat.Character));
        characterProp.Should().NotBeNull();
        characterProp!.GetColumnName().Should().Be("character_type");
    }

    [Fact]
    public void CatsTable_HasForeignKeyToUsersTable()
    {
        using var dbContext = CreateDbContext();
        var catEntity = dbContext.Model.FindEntityType(typeof(Cat));

        catEntity.Should().NotBeNull();
        var foreignKey = catEntity!.GetForeignKeys().FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(User));
        foreignKey.Should().NotBeNull();
        foreignKey!.Properties.Should().ContainSingle(p => p.Name == nameof(Cat.OwnerId));
        foreignKey.DeleteBehavior.Should().Be(DeleteBehavior.Restrict);
    }

    [Fact]
    public void CatEntity_CharacterValueConverter_ConvertsCorrectly()
    {
        using var dbContext = CreateDbContext();
        var catEntity = dbContext.Model.FindEntityType(typeof(Cat));

        var characterProp = catEntity!.FindProperty(nameof(Cat.Character));
        characterProp.Should().NotBeNull();

        var converter = characterProp!.GetValueConverter();
        converter.Should().NotBeNull();

        var toProvider = converter!.ConvertToProvider(CatCharacter.Aggressive);
        toProvider.Should().Be("Aggressive");

        var fromProvider = converter.ConvertFromProvider("Aggressive") as CatCharacter;
        fromProvider.Should().NotBeNull();
        fromProvider!.Type.Should().Be(CharacterType.Aggressive);
        fromProvider.Name.Should().Be("Агрессивный");
    }

    [Fact]
    public void CatEntity_ShouldHaveConcurrencyToken_Configured()
    {
        using var dbContext = CreateDbContext();
        var catEntity = dbContext.Model.FindEntityType(typeof(Cat));

        catEntity.Should().NotBeNull();
        var xminProp = catEntity!.FindProperty("xmin");
        xminProp.Should().NotBeNull();
        xminProp!.IsConcurrencyToken.Should().BeTrue();
        xminProp.ValueGenerated.Should().Be(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate);
    }
}
