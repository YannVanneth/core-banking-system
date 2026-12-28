namespace CoreBankingSystem.Domain.Enums;

/// <summary>
/// Represents the KYC and operational status of a customer.
/// </summary>
public enum CustomerStatus
{
    /// <summary>Customer profile created but pending KYC verification.</summary>
    PendingVerification = 1,

    /// <summary>Verified customer allowed to hold active accounts and transact.</summary>
    Active = 2,

    /// <summary>Temporarily restricted from opening accounts or transacting.</summary>
    Suspended = 3,

    /// <summary>Customer relationship permanently closed.</summary>
    Closed = 4
}
