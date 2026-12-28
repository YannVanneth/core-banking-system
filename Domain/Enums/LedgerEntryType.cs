namespace CoreBankingSystem.Domain.Enums;

/// <summary>
/// Double-entry bookkeeping side of a ledger posting.
/// </summary>
public enum LedgerEntryType
{
    /// <summary>Decreases a customer liability (deposit) account balance.</summary>
    Debit = 1,

    /// <summary>Increases a customer liability (deposit) account balance.</summary>
    Credit = 2
}
