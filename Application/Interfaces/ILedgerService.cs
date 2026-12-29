using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Interfaces;

public interface ILedgerService
{
    Task<PagedResult<LedgerEntryResponse>> GetEntriesAsync(
        int page,
        int pageSize,
        Guid? accountId,
        Guid? transactionId,
        LedgerEntryType? entryType,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    Task<LedgerEntryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<LedgerEntryResponse>> GetAccountStatementAsync(
        Guid accountId,
        int page,
        int pageSize,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LedgerEntryResponse>> GetByTransactionIdAsync(
        Guid transactionId,
        CancellationToken cancellationToken = default);
}
