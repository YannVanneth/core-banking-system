using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Common.Dtos;

public sealed record LedgerEntryResponse(
    Guid Id,
    Guid TransactionId,
    Guid BankAccountId,
    LedgerEntryType EntryType,
    decimal Amount,
    Currency Currency,
    decimal BalanceAfter,
    string? Description,
    DateTimeOffset CreatedAt);
