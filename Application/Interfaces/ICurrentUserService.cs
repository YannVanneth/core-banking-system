using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Interfaces;

/// <summary>
/// Provides strongly-typed access to the authenticated caller's identity and request metadata.
/// </summary>
public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    UserRole? Role { get; }
    Guid? CustomerId { get; }
    bool IsAuthenticated { get; }
    bool IsStaff { get; }
    string PerformedBy { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }
}
