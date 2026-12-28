namespace CoreBankingSystem.Domain.Enums;

/// <summary>
/// Defines the product category of a bank account.
/// </summary>
public enum AccountType
{
    /// <summary>Everyday checking/current account with standard interest rate.</summary>
    Standard = 1,

    /// <summary>Savings account earning periodic interest.</summary>
    Savings = 2,

    /// <summary>Fixed-term deposit account with locked maturity period.</summary>
    Fixed = 3
}
