using System.Text.RegularExpressions;
using CoreBankingSystem.Domain.Enums;
using CoreBankingSystem.Domain.Exceptions;
using CoreBankingSystem.Domain.ValueObjects;

namespace CoreBankingSystem.Domain.Entities;

public sealed partial class BankAccount : BaseEntity
{
    private readonly List<LedgerEntry> _ledgerEntries = [];

    public string AccountNumber { get; private set; } = string.Empty;
    public Guid CustomerId { get; private set; }
    public AccountType AccountType { get; private set; }
    public Currency Currency { get; private set; }
    public decimal Balance { get; private set; }
    public AccountStatus Status { get; private set; }

    /// <summary>
    /// Optimistic concurrency token updated on every state/balance mutation to prevent lost updates.
    /// </summary>
    public Guid ConcurrencyStamp { get; private set; } = Guid.NewGuid();

    public Customer? Customer { get; private set; }
    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries.AsReadOnly();

    public Money CurrentBalance => new(Balance, Currency);

    // Required by EF Core
    private BankAccount()
    {
    }

    public BankAccount(
        string accountNumber,
        Guid customerId,
        AccountType accountType,
        Currency currency,
        decimal initialBalance = 0m)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("CustomerId is required.");

        if (initialBalance < 0)
            throw new DomainException("Initial balance cannot be negative.");

        AccountNumber = ValidateAccountNumber(accountNumber);
        CustomerId = customerId;
        AccountType = accountType;
        Currency = currency;
        Balance = NormalizeAmount(initialBalance, currency);
        Status = AccountStatus.Active;
    }

    public void Deposit(decimal amount)
    {
        EnsureActive("deposit");

        var normalized = NormalizePositiveAmount(amount, Currency);
        Balance += normalized;
        MarkMutated();
    }

    public void Withdraw(decimal amount)
    {
        EnsureActive("withdraw");

        var normalized = NormalizePositiveAmount(amount, Currency);
        if (Balance < normalized)
            throw new InsufficientFundsException(Id, normalized, Balance, Currency);

        Balance -= normalized;
        MarkMutated();
    }

    public void Freeze()
    {
        if (Status != AccountStatus.Active)
            throw new InvalidAccountStateException(Id, Status, "freeze");

        Status = AccountStatus.Frozen;
        MarkMutated();
    }

    public void Unfreeze()
    {
        if (Status != AccountStatus.Frozen)
            throw new InvalidAccountStateException(Id, Status, "unfreeze");

        Status = AccountStatus.Active;
        MarkMutated();
    }

    public void Block()
    {
        if (Status is AccountStatus.Blocked or AccountStatus.Closed)
            throw new InvalidAccountStateException(Id, Status, "block");

        Status = AccountStatus.Blocked;
        MarkMutated();
    }

    public void Close()
    {
        if (Status == AccountStatus.Closed)
            throw new InvalidAccountStateException(Id, Status, "close");

        if (Balance != 0m)
            throw new DomainException($"Cannot close account '{AccountNumber}' with a non-zero balance ({CurrentBalance}).");

        Status = AccountStatus.Closed;
        MarkMutated();
    }

    private void EnsureActive(string operation)
    {
        if (Status != AccountStatus.Active)
            throw new InvalidAccountStateException(Id, Status, operation);
    }

    private void MarkMutated()
    {
        ConcurrencyStamp = Guid.NewGuid();
        Touch();
    }

    private static string ValidateAccountNumber(string value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (!AccountNumberRegex().IsMatch(trimmed))
            throw new DomainException("Account number must be 10 to 20 numeric digits.");

        return trimmed;
    }

    private static decimal NormalizePositiveAmount(decimal amount, Currency currency)
    {
        var normalized = NormalizeAmount(amount, currency);
        if (normalized <= 0m)
            throw new DomainException("Transaction amount must be greater than zero.");

        return normalized;
    }

    private static decimal NormalizeAmount(decimal amount, Currency currency) =>
        currency == Currency.Riel
            ? decimal.Round(amount, 0, MidpointRounding.AwayFromZero)
            : decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

    [GeneratedRegex(@"^[0-9]{10,20}$")]
    private static partial Regex AccountNumberRegex();
}
