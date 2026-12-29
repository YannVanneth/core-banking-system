using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;

namespace CoreBankingSystem.Application.Interfaces;

public interface IAuditLogService
{
    Task<PagedResult<AuditLogResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? entityName,
        Guid? entityId,
        string? action,
        string? performedBy,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    Task<AuditLogResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AuditLogResponse>> GetByEntityAsync(
        string entityName,
        Guid entityId,
        CancellationToken cancellationToken = default);
}
