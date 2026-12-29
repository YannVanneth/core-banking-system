using System.ComponentModel.DataAnnotations;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Common.Dtos;

public sealed record TransactionResponse(
    Guid Id,
    string ReferenceNumber,
    string IdempotencyKey,
    TransactionType Type,
    TransactionStatus Status,
    Currency Currency,
    decimal Amount,
    Guid? SourceAccountId,
    Guid? DestinationAccountId,
    string? Description,
    DateTimeOffset? ProcessedAt,
    string? FailureReason,
    DateTimeOffset CreatedAt);

public sealed record DepositRequest(
    [property: Required]
    Guid DestinationAccountId,
    [property: Required]
    Currency Currency,
    [property: Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    decimal Amount,
    [property: StringLength(500)]
    string? Description = null);

public sealed record WithdrawalRequest(
    [property: Required]
    Guid SourceAccountId,
    [property: Required]
    Currency Currency,
    [property: Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    decimal Amount,
    [property: StringLength(500)]
    string? Description = null);

public sealed record TransferRequest(
    [property: Required]
    Guid SourceAccountId,
    [property: Required]
    Guid DestinationAccountId,
    [property: Required]
    Currency Currency,
    [property: Range(typeof(decimal), "0.01", "79228162514264337593543950335")]
    decimal Amount,
    [property: StringLength(500)]
    string? Description = null);

public sealed record ReverseTransactionRequest(
    [property: Required, StringLength(500, MinimumLength = 3)]
    string Reason);
