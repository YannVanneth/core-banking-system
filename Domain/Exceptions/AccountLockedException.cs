namespace CoreBankingSystem.Domain.Exceptions;

/// <summary>
/// Raised when an account is temporarily locked due to repeated failed login attempts.
/// </summary>
public sealed class AccountLockedException(DateTimeOffset lockedUntil)
    : Exception($"Account is temporarily locked due to multiple failed login attempts. Try again after {lockedUntil:O}.")
{
    public DateTimeOffset LockedUntil { get; } = lockedUntil;
}
