using System.ComponentModel.DataAnnotations;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Common.Dtos;

public sealed record RegisterRequest(
    [property: Required, StringLength(100, MinimumLength = 2)] string FullName,
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: Required, StringLength(128, MinimumLength = 12)] string Password);

public sealed record CreateStaffUserRequest(
    [property: Required, StringLength(100, MinimumLength = 2)] string FullName,
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: Required, StringLength(128, MinimumLength = 12)] string Password,
    [property: Required] UserRole Role,
    Guid? CustomerId = null);

public sealed record LoginRequest(
    [property: Required, EmailAddress, StringLength(254)] string Email,
    [property: Required, StringLength(128, MinimumLength = 1)] string Password);

public sealed record RefreshTokenRequest(
    [property: Required, StringLength(512, MinimumLength = 16)] string RefreshToken);

public sealed record LogoutRequest(
    [property: StringLength(512)] string? RefreshToken = null,
    bool RevokeAllSessions = false);

public sealed record ChangePasswordRequest(
    [property: Required, StringLength(128, MinimumLength = 1)] string CurrentPassword,
    [property: Required, StringLength(128, MinimumLength = 12)] string NewPassword);

public sealed record UserProfileResponse(
    Guid Id,
    string Email,
    string FullName,
    UserRole Role,
    Guid? CustomerId,
    bool IsActive,
    DateTimeOffset? LastLoginAt,
    DateTimeOffset CreatedAt);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt,
    string TokenType,
    UserProfileResponse User);
