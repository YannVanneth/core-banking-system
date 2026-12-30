using System.Text.RegularExpressions;
using CoreBankingSystem.Domain.Enums;
using CoreBankingSystem.Domain.Exceptions;

namespace CoreBankingSystem.Domain.Entities;

/// <summary>
/// Authenticated identity principal for CoreBankingSystem (Admin, Teller, or Customer portal user).
/// </summary>
public sealed partial class User : BaseEntity
{
    public const int DefaultMaxFailedLoginAttempts = 5;
    public static readonly TimeSpan DefaultLockoutDuration = TimeSpan.FromMinutes(15);

    private readonly List<RefreshToken> _refreshTokens = [];

    public string Email { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }
    public Guid? CustomerId { get; private set; }
    public bool IsActive { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTimeOffset? LockoutEnd { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }
    public Guid ConcurrencyStamp { get; private set; } = Guid.NewGuid();

    public Customer? Customer { get; private set; }
    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    // Required by EF Core
    private User()
    {
    }

    public User(
        string email,
        string fullName,
        string passwordHash,
        UserRole role,
        Guid? customerId = null)
    {
        if (!Enum.IsDefined(role))
            throw new DomainException($"Unsupported user role '{role}'.");

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Password hash is required.");

        if (customerId.HasValue && customerId.Value == Guid.Empty)
            throw new DomainException("CustomerId cannot be empty when specified.");

        Email = ValidateEmail(email);
        FullName = ValidateFullName(fullName);
        PasswordHash = passwordHash;
        Role = role;
        CustomerId = customerId;
        IsActive = true;
    }

    public bool IsLockedOut(DateTimeOffset utcNow) =>
        LockoutEnd.HasValue && LockoutEnd.Value > utcNow;

    /// <summary>
    /// Records a failed login attempt and locks the account when the threshold is reached.
    /// Returns true if this attempt triggered a lockout.
    /// </summary>
    public bool RecordFailedLogin(
        DateTimeOffset utcNow,
        int maxFailedAttempts = DefaultMaxFailedLoginAttempts,
        TimeSpan? lockoutDuration = null)
    {
        if (LockoutEnd.HasValue && LockoutEnd.Value <= utcNow)
        {
            FailedLoginAttempts = 0;
            LockoutEnd = null;
        }

        FailedLoginAttempts++;

        var lockedOut = false;
        if (FailedLoginAttempts >= maxFailedAttempts)
        {
            LockoutEnd = utcNow.Add(lockoutDuration ?? DefaultLockoutDuration);
            lockedOut = true;
        }

        TouchWithConcurrency();
        return lockedOut;
    }

    public void RecordSuccessfulLogin(DateTimeOffset utcNow)
    {
        FailedLoginAttempts = 0;
        LockoutEnd = null;
        LastLoginAt = utcNow;
        TouchWithConcurrency();
    }

    public void ChangePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new DomainException("Password hash is required.");

        PasswordHash = newPasswordHash;
        FailedLoginAttempts = 0;
        LockoutEnd = null;
        TouchWithConcurrency();
    }

    public void ChangeRole(UserRole newRole)
    {
        if (!Enum.IsDefined(newRole))
            throw new DomainException($"Unsupported user role '{newRole}'.");

        Role = newRole;
        TouchWithConcurrency();
    }

    public void LinkCustomer(Guid customerId)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("CustomerId is required.");

        CustomerId = customerId;
        TouchWithConcurrency();
    }

    public void Activate()
    {
        IsActive = true;
        FailedLoginAttempts = 0;
        LockoutEnd = null;
        TouchWithConcurrency();
    }

    public void Deactivate()
    {
        IsActive = false;
        TouchWithConcurrency();
    }

    private void TouchWithConcurrency()
    {
        ConcurrencyStamp = Guid.NewGuid();
        Touch();
    }

    private static string ValidateEmail(string value)
    {
        var trimmed = value?.Trim().ToLowerInvariant() ?? string.Empty;
        if (trimmed.Length is < 5 or > 254 || !EmailRegex().IsMatch(trimmed))
            throw new DomainException("A valid email address is required.");

        return trimmed;
    }

    private static string ValidateFullName(string value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length is < 2 or > 100 || !FullNameRegex().IsMatch(trimmed))
            throw new DomainException("Full name must be 2 to 100 characters and contain only letters, spaces, hyphens, apostrophes, or periods.");

        return trimmed;
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^[\p{L}\s'.-]+$")]
    private static partial Regex FullNameRegex();
}
