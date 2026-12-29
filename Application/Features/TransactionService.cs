using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Features;

public class TransactionService : ITransactionService
{
    public Task<PagedResult<TransactionResponse>> GetAllAsync(
        int page,
        int pageSize,
        Guid? accountId,
        TransactionType? type,
        TransactionStatus? status,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TransactionResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TransactionResponse?> GetByReferenceAsync(string referenceNumber, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TransactionResponse> DepositAsync(
        DepositRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TransactionResponse> WithdrawAsync(
        WithdrawalRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TransactionResponse> TransferAsync(
        TransferRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<TransactionResponse?> ReverseAsync(
        Guid id,
        ReverseTransactionRequest request,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
