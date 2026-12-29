using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Features;

public class LedgerService : ILedgerService
{
    public Task<PagedResult<LedgerEntryResponse>> GetEntriesAsync(
        int page,
        int pageSize,
        Guid? accountId,
        Guid? transactionId,
        LedgerEntryType? entryType,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<LedgerEntryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<PagedResult<LedgerEntryResponse>> GetAccountStatementAsync(
        Guid accountId,
        int page,
        int pageSize,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyList<LedgerEntryResponse>> GetByTransactionIdAsync(
        Guid transactionId,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
