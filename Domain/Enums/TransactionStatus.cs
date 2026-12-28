namespace CoreBankingSystem.Domain.Enums;

/// <summary>
/// Processing state of a financial transaction.
/// </summary>
public enum TransactionStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3,
    Reversed = 4
}
