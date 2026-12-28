using CoreBankingSystem.Domain.Exceptions;

namespace CoreBankingSystem.Domain.Entities;

/// <summary>
/// Immutable compliance and security audit trail entry for sensitive banking actions.
/// </summary>
public sealed class AuditLog : BaseEntity
{
    public string EntityName { get; private set; } = string.Empty;
    public Guid EntityId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string PerformedBy { get; private set; } = string.Empty;
    public string? Details { get; private set; }
    public string? IpAddress { get; private set; }

    // Required by EF Core
    private AuditLog()
    {
    }

    public AuditLog(
        string entityName,
        Guid entityId,
        string action,
        string performedBy,
        string? details = null,
        string? ipAddress = null)
    {
        if (string.IsNullOrWhiteSpace(entityName))
            throw new DomainException("EntityName is required.");

        if (entityId == Guid.Empty)
            throw new DomainException("EntityId is required.");

        if (string.IsNullOrWhiteSpace(action))
            throw new DomainException("Action is required.");

        if (string.IsNullOrWhiteSpace(performedBy))
            throw new DomainException("PerformedBy is required.");

        EntityName = entityName.Trim();
        EntityId = entityId;
        Action = action.Trim();
        PerformedBy = performedBy.Trim();
        Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim();
        IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress.Trim();
    }
}
