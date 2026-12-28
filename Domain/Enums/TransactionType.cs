namespace CoreBankingSystem.Domain.Enums;

/// <summary>
/// Categorizes the financial operation represented by a transaction.
/// </summary>
public enum TransactionType
{
    Deposit = 1,
    Withdrawal = 2,
    Transfer = 3,
    Fee = 4,
    Interest = 5,
    Reversal = 6
}
