using System.ComponentModel.DataAnnotations;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Common.Dtos;

public sealed record BankAccountResponse(
    Guid Id,
    string AccountNumber,
    Guid CustomerId,
    AccountType AccountType,
    Currency Currency,
    decimal Balance,
    AccountStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record AccountBalanceResponse(
    Guid AccountId,
    string AccountNumber,
    decimal Balance,
    Currency Currency,
    AccountStatus Status,
    DateTimeOffset AsOf);

public sealed record OpenBankAccountRequest(
    [property: Required]
    Guid CustomerId,
    [property: Required]
    AccountType AccountType,
    [property: Required]
    Currency Currency,
    [property: Range(0, double.MaxValue)]
    decimal InitialBalance = 0m);
