using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CoreBankingSystem.Application.Common.Security;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Infrastructure.Security;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId
    {
        get
        {
            var value = Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var userId) ? userId : null;
        }
    }

    public string? Email =>
        Principal?.FindFirstValue(JwtRegisteredClaimNames.Email)
        ?? Principal?.FindFirstValue(ClaimTypes.Email);

    public UserRole? Role
    {
        get
        {
            var value = Principal?.FindFirstValue("role")
                ?? Principal?.FindFirstValue(ClaimTypes.Role);
            return Enum.TryParse<UserRole>(value, ignoreCase: true, out var role) ? role : null;
        }
    }

    public Guid? CustomerId
    {
        get
        {
            var value = Principal?.FindFirstValue(CustomClaimTypes.CustomerId);
            return Guid.TryParse(value, out var customerId) ? customerId : null;
        }
    }

    public bool IsStaff => Role is UserRole.Admin or UserRole.Teller;

    public string PerformedBy =>
        Email
        ?? UserId?.ToString()
        ?? Principal?.Identity?.Name
        ?? "system";

    public string? IpAddress =>
        httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    public string? UserAgent
    {
        get
        {
            var ua = httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();
            return string.IsNullOrWhiteSpace(ua) ? null : ua;
        }
    }
}
