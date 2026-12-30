using CoreBankingSystem.Domain.Exceptions;

namespace CoreBankingSystem.Domain.Entities;

/// <summary>
/// Persisted hashed refresh token supporting token rotation and reuse detection via TokenFamilyId.
/// </summary>
public sealed class RefreshToken : BaseEntity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public Guid TokenFamilyId { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }
    public string? RevokedReason { get; private set; }
    public string? CreatedByIp { get; private set; }
    public string? UserAgent { get; private set; }

    public User User { get; private set; } = null!;

    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsExpired(DateTimeOffset utcNow) => utcNow >= ExpiresAt;
    public bool IsActive(DateTimeOffset utcNow) => !IsRevoked && !IsExpired(utcNow);

    // Required by EF Core
    private RefreshToken()
    {
    }

    public RefreshToken(
        Guid userId,
        string tokenHash,
        Guid tokenFamilyId,
        DateTimeOffset expiresAt,
        string? createdByIp = null,
        string? userAgent = null)
    {
        if (userId == Guid.Empty)
            throw new DomainException("UserId is required.");

        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new DomainException("TokenHash is required.");

        if (tokenFamilyId == Guid.Empty)
            throw new DomainException("TokenFamilyId is required.");

        if (expiresAt <= DateTimeOffset.UtcNow)
            throw new DomainException("Refresh token expiration must be in the future.");

        UserId = userId;
        TokenHash = tokenHash.Trim();
        TokenFamilyId = tokenFamilyId;
        ExpiresAt = expiresAt;
        CreatedByIp = string.IsNullOrWhiteSpace(createdByIp) ? null : Truncate(createdByIp.Trim(), 45);
        UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : Truncate(userAgent.Trim(), 256);
    }

    public void Revoke(DateTimeOffset utcNow, string reason, string? replacedByTokenHash = null)
    {
        if (IsRevoked)
            return;

        RevokedAt = utcNow;
        RevokedReason = string.IsNullOrWhiteSpace(reason) ? "Revoked" : Truncate(reason.Trim(), 200);
        ReplacedByTokenHash = string.IsNullOrWhiteSpace(replacedByTokenHash) ? null : replacedByTokenHash.Trim();
        Touch();
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
