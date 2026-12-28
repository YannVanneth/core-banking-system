using CoreBankingSystem.Domain.Enums;
using CoreBankingSystem.Domain.Exceptions;

namespace CoreBankingSystem.Domain.Entities;

/// <summary>
/// Immutable double-entry accounting record representing a single debit or credit posting on an account.
/// </summary>
public sealed class LedgerEntry : BaseEntity
{
    public Guid TransactionId { get; private set; }
    public Guid BankAccountId { get; private set; }
    public LedgerEntryType EntryType { get; private set; }
    public decimal Amount { get; private set; }
    public Currency Currency { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public string? Description { get; private set; }

    public Transaction? Transaction { get; private set; }
    public BankAccount? BankAccount { get; private set; }

    // Required by EF Core
    private LedgerEntry()
    {
    }

    public LedgerEntry(
        Guid transactionId,
        Guid bankAccountId,
        LedgerEntryType entryType,
        decimal amount,
        Currency currency,
        decimal balanceAfter,
        string? description = null)
    {
        if (transactionId == Guid.Empty)
            throw new DomainException("TransactionId is required.");

        if (bankAccountId == Guid.Empty)
            throw new DomainException("BankAccountId is required.");

        if (amount <= 0m)
            throw new DomainException("Ledger entry amount must be greater than zero.");

        if (balanceAfter < 0m)
            throw new DomainException("BalanceAfter cannot be negative.");

        TransactionId = transactionId;
        BankAccountId = bankAccountId;
        EntryType = entryType;
        Amount = currency == Currency.Riel
            ? decimal.Round(amount, 0, MidpointRounding.AwayFromZero)
            : decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency;
        BalanceAfter = currency == Currency.Riel
            ? decimal.Round(balanceAfter, 0, MidpointRounding.AwayFromZero)
            : decimal.Round(balanceAfter, 2, MidpointRounding.AwayFromZero);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
