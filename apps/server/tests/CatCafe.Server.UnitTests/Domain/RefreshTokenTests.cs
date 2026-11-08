using CatCafe.Server.Domain.Users;
using FluentAssertions;
using Xunit;

namespace CatCafe.Server.UnitTests.Domain;

public class RefreshTokenTests
{
    [Fact]
    public void RefreshToken_Created_HasCorrectInitialState()
    {
        var id = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddDays(7);

        var token = new RefreshToken(id, userId, "hash123", familyId, now, expiresAt);

        token.Id.Should().Be(id);
        token.UserId.Should().Be(userId);
        token.TokenHash.Should().Be("hash123");
        token.FamilyId.Should().Be(familyId);
        token.CreatedAtUtc.Should().Be(now);
        token.ExpiresAtUtc.Should().Be(expiresAt);
        token.IsActive.Should().BeTrue();
        token.IsUsed.Should().BeFalse();
        token.IsRevoked.Should().BeFalse();
        token.UsedAtUtc.Should().BeNull();
        token.ReplacedByTokenId.Should().BeNull();
    }

    [Fact]
    public void RefreshToken_MarkUsed_UpdatesStateCorrectly()
    {
        var now = DateTimeOffset.UtcNow;
        var token = new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), "hash", Guid.NewGuid(), now, now.AddDays(7));
        var replacedById = Guid.NewGuid();
        var usedAt = DateTimeOffset.UtcNow;

        token.MarkUsed(replacedById, usedAt);

        token.IsUsed.Should().BeTrue();
        token.IsActive.Should().BeFalse();
        token.UsedAtUtc.Should().Be(usedAt);
        token.ReplacedByTokenId.Should().Be(replacedById);
    }

    [Fact]
    public void RefreshToken_Revoke_MarksAsRevoked()
    {
        var now = DateTimeOffset.UtcNow;
        var token = new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), "hash", Guid.NewGuid(), now, now.AddDays(7));

        token.Revoke("SecurityBreach", now);

        token.IsRevoked.Should().BeTrue();
        token.IsActive.Should().BeFalse();
        token.RevokedReason.Should().Be("SecurityBreach");
    }

    [Fact]
    public void RefreshToken_InvalidArguments_ThrowsException()
    {
        var now = DateTimeOffset.UtcNow;

        FluentActions.Invoking(() => new RefreshToken(Guid.Empty, Guid.NewGuid(), "hash", Guid.NewGuid(), now, now.AddDays(1)))
            .Should().Throw<ArgumentException>();

        FluentActions.Invoking(() => new RefreshToken(Guid.NewGuid(), Guid.Empty, "hash", Guid.NewGuid(), now, now.AddDays(1)))
            .Should().Throw<ArgumentException>();

        FluentActions.Invoking(() => new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), "", Guid.NewGuid(), now, now.AddDays(1)))
            .Should().Throw<ArgumentException>();

        FluentActions.Invoking(() => new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), "hash", Guid.Empty, now, now.AddDays(1)))
            .Should().Throw<ArgumentException>();

        FluentActions.Invoking(() => new RefreshToken(Guid.NewGuid(), Guid.NewGuid(), "hash", Guid.NewGuid(), now, now.AddDays(-1)))
            .Should().Throw<ArgumentException>();
    }
}
