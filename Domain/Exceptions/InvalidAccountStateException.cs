using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Domain.Exceptions;

public sealed class InvalidAccountStateException : DomainException
{
    public Guid AccountId { get; }
    public AccountStatus CurrentStatus { get; }

    public InvalidAccountStateException(Guid accountId, AccountStatus currentStatus, string operation)
        : base($"Cannot perform '{operation}' on account '{accountId}' while its status is '{currentStatus}'.")
    {
        AccountId = accountId;
        CurrentStatus = currentStatus;
    }
}
