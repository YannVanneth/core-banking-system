using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Interfaces;

namespace CoreBankingSystem.Application.Features;

public class AuditLogService : IAuditLogService
{
    public Task<PagedResult<AuditLogResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? entityName,
        Guid? entityId,
        string? action,
        string? performedBy,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<AuditLogResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<IReadOnlyList<AuditLogResponse>> GetByEntityAsync(
        string entityName,
        Guid entityId,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
