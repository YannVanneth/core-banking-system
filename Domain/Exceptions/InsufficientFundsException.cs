using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Domain.Exceptions;

public sealed class InsufficientFundsException : DomainException
{
    public Guid AccountId { get; }
    public decimal RequestedAmount { get; }
    public decimal AvailableBalance { get; }
    public Currency Currency { get; }

    public InsufficientFundsException(
        Guid accountId,
        decimal requestedAmount,
        decimal availableBalance,
        Currency currency)
        : base($"Account '{accountId}' has insufficient funds. Requested: {requestedAmount} {currency}, Available: {availableBalance} {currency}.")
    {
        AccountId = accountId;
        RequestedAmount = requestedAmount;
        AvailableBalance = availableBalance;
        Currency = currency;
    }
}
