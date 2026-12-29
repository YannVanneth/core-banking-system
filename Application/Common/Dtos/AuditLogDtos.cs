namespace CoreBankingSystem.Application.Common.Dtos;

public sealed record AuditLogResponse(
    Guid Id,
    string EntityName,
    Guid EntityId,
    string Action,
    string PerformedBy,
    string? Details,
    string? IpAddress,
    DateTimeOffset CreatedAt);
