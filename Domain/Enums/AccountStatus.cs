namespace CoreBankingSystem.Domain.Enums;

/// <summary>
/// Represents the lifecycle state of a bank account.
/// </summary>
public enum AccountStatus
{
    /// <summary>Account is open and allowed to transact normally.</summary>
    Active = 1,

    /// <summary>Account is temporarily restricted (e.g., compliance or customer request).</summary>
    Frozen = 2,

    /// <summary>Account is permanently disabled due to fraud, legal, or policy violation.</summary>
    Blocked = 3,

    /// <summary>Account has been formally closed with a zero balance.</summary>
    Closed = 4
}
