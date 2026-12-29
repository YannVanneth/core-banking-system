using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Interfaces;

public interface ITransactionService
{
    Task<PagedResult<TransactionResponse>> GetAllAsync(
        int page,
        int pageSize,
        Guid? accountId,
        TransactionType? type,
        TransactionStatus? status,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    Task<TransactionResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TransactionResponse?> GetByReferenceAsync(string referenceNumber, CancellationToken cancellationToken = default);

    Task<TransactionResponse> DepositAsync(
        DepositRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<TransactionResponse> WithdrawAsync(
        WithdrawalRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<TransactionResponse> TransferAsync(
        TransferRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<TransactionResponse?> ReverseAsync(
        Guid id,
        ReverseTransactionRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}
