using CatCafe.Server.Domain.Common;

namespace CatCafe.Server.Domain.Users;

public class RefreshToken : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public Guid FamilyId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? UsedAtUtc { get; private set; }
    public bool IsRevoked { get; private set; }
    public string? RevokedReason { get; private set; }
    public Guid? ReplacedByTokenId { get; private set; }

    public bool IsActive => !IsRevoked && UsedAtUtc == null && ExpiresAtUtc > DateTimeOffset.UtcNow;
    public bool IsExpired => ExpiresAtUtc <= DateTimeOffset.UtcNow;
    public bool IsUsed => UsedAtUtc != null;

    protected RefreshToken() : base(default) { }

    public RefreshToken(
        Guid id,
        Guid userId,
        string tokenHash,
        Guid familyId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc) : base(id)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id cannot be empty.", nameof(id));
        if (userId == Guid.Empty) throw new ArgumentException("UserId cannot be empty.", nameof(userId));
        if (string.IsNullOrWhiteSpace(tokenHash)) throw new ArgumentException("TokenHash cannot be empty.", nameof(tokenHash));
        if (familyId == Guid.Empty) throw new ArgumentException("FamilyId cannot be empty.", nameof(familyId));
        if (expiresAtUtc <= createdAtUtc) throw new ArgumentException("ExpiresAtUtc must be greater than CreatedAtUtc.", nameof(expiresAtUtc));

        UserId = userId;
        TokenHash = tokenHash;
        FamilyId = familyId;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        IsRevoked = false;
    }

    public void MarkUsed(Guid replacedByTokenId, DateTimeOffset usedAtUtc)
    {
        UsedAtUtc = usedAtUtc;
        ReplacedByTokenId = replacedByTokenId;
    }

    public void Revoke(string reason, DateTimeOffset revokedAtUtc)
    {
        IsRevoked = true;
        RevokedReason = reason;
    }
}
