using CoreBankingSystem.Domain.Enums;
using CoreBankingSystem.Domain.Exceptions;

namespace CoreBankingSystem.Domain.Entities;

/// <summary>
/// Represents a financial operation (deposit, withdrawal, transfer, fee, interest, or reversal).
/// </summary>
public sealed class Transaction : BaseEntity
{
    private readonly List<LedgerEntry> _ledgerEntries = [];

    public string ReferenceNumber { get; private set; } = string.Empty;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public TransactionType Type { get; private set; }
    public TransactionStatus Status { get; private set; }
    public Currency Currency { get; private set; }
    public decimal Amount { get; private set; }
    public Guid? SourceAccountId { get; private set; }
    public Guid? DestinationAccountId { get; private set; }
    public string? Description { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public string? FailureReason { get; private set; }

    public BankAccount? SourceAccount { get; private set; }
    public BankAccount? DestinationAccount { get; private set; }
    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries.AsReadOnly();

    // Required by EF Core
    private Transaction()
    {
    }

    private Transaction(
        string referenceNumber,
        string idempotencyKey,
        TransactionType type,
        Currency currency,
        decimal amount,
        Guid? sourceAccountId,
        Guid? destinationAccountId,
        string? description)
    {
        if (string.IsNullOrWhiteSpace(referenceNumber))
            throw new DomainException("Transaction reference number is required.");

        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new DomainException("Idempotency key is required.");

        if (amount <= 0m)
            throw new DomainException("Transaction amount must be greater than zero.");

        ReferenceNumber = referenceNumber.Trim();
        IdempotencyKey = idempotencyKey.Trim();
        Type = type;
        Status = TransactionStatus.Pending;
        Currency = currency;
        Amount = currency == Currency.Riel
            ? decimal.Round(amount, 0, MidpointRounding.AwayFromZero)
            : decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        SourceAccountId = sourceAccountId;
        DestinationAccountId = destinationAccountId;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public static Transaction CreateDeposit(
        string referenceNumber,
        string idempotencyKey,
        Guid destinationAccountId,
        Currency currency,
        decimal amount,
        string? description = null)
    {
        if (destinationAccountId == Guid.Empty)
            throw new DomainException("DestinationAccountId is required for a deposit.");

        return new Transaction(
            referenceNumber,
            idempotencyKey,
            TransactionType.Deposit,
            currency,
            amount,
            sourceAccountId: null,
            destinationAccountId: destinationAccountId,
            description);
    }

    public static Transaction CreateWithdrawal(
        string referenceNumber,
        string idempotencyKey,
        Guid sourceAccountId,
        Currency currency,
        decimal amount,
        string? description = null)
    {
        if (sourceAccountId == Guid.Empty)
            throw new DomainException("SourceAccountId is required for a withdrawal.");

        return new Transaction(
            referenceNumber,
            idempotencyKey,
            TransactionType.Withdrawal,
            currency,
            amount,
            sourceAccountId: sourceAccountId,
            destinationAccountId: null,
            description);
    }

    public static Transaction CreateTransfer(
        string referenceNumber,
        string idempotencyKey,
        Guid sourceAccountId,
        Guid destinationAccountId,
        Currency currency,
        decimal amount,
        string? description = null)
    {
        if (sourceAccountId == Guid.Empty || destinationAccountId == Guid.Empty)
            throw new DomainException("Both source and destination accounts are required for a transfer.");

        if (sourceAccountId == destinationAccountId)
            throw new DomainException("Source and destination accounts cannot be the same.");

        return new Transaction(
            referenceNumber,
            idempotencyKey,
            TransactionType.Transfer,
            currency,
            amount,
            sourceAccountId,
            destinationAccountId,
            description);
    }

    public void AddLedgerEntry(LedgerEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.TransactionId != Id)
            throw new DomainException("Ledger entry does not belong to this transaction.");

        _ledgerEntries.Add(entry);
    }

    public void MarkCompleted()
    {
        if (Status != TransactionStatus.Pending)
            throw new DomainException($"Cannot complete transaction '{ReferenceNumber}' from status '{Status}'.");

        Status = TransactionStatus.Completed;
        ProcessedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void MarkFailed(string reason)
    {
        if (Status != TransactionStatus.Pending)
            throw new DomainException($"Cannot mark transaction '{ReferenceNumber}' as failed from status '{Status}'.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("A failure reason is required.");

        Status = TransactionStatus.Failed;
        FailureReason = reason.Trim();
        ProcessedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void MarkReversed()
    {
        if (Status != TransactionStatus.Completed)
            throw new DomainException($"Only completed transactions can be reversed. Current status: '{Status}'.");

        Status = TransactionStatus.Reversed;
        Touch();
    }
}
