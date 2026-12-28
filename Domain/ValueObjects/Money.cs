using CoreBankingSystem.Domain.Enums;
using CoreBankingSystem.Domain.Exceptions;

namespace CoreBankingSystem.Domain.ValueObjects;

/// <summary>
/// Immutable monetary value paired with its currency.
/// </summary>
public readonly record struct Money
{
    public decimal Amount { get; }
    public Currency Currency { get; }

    public Money(decimal amount, Currency currency)
    {
        if (amount < 0)
            throw new DomainException("Monetary amount cannot be negative.");

        Amount = currency == Currency.Riel
            ? decimal.Round(amount, 0, MidpointRounding.AwayFromZero)
            : decimal.Round(amount, 2, MidpointRounding.AwayFromZero);

        Currency = currency;
    }

    public static Money Zero(Currency currency) => new(0m, currency);

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        if (other.Amount > Amount)
            throw new DomainException($"Resulting monetary amount cannot be negative ({Amount} - {other.Amount} {Currency}).");

        return new Money(Amount - other.Amount, Currency);
    }

    private void EnsureSameCurrency(Money other)
    {
        if (Currency != other.Currency)
            throw new DomainException($"Currency mismatch: cannot combine {Currency} with {other.Currency}.");
    }

    public override string ToString() =>
        Currency == Currency.Riel ? $"{Amount:N0} KHR" : $"{Amount:N2} USD";
}
