using System.ComponentModel.DataAnnotations;

namespace CoreBankingSystem.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    [MinLength(32, ErrorMessage = "Jwt:SigningKey must be at least 32 characters (256 bits) for HS256.")]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 60)]
    public int AccessTokenExpirationMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int RefreshTokenExpirationDays { get; init; } = 7;
}
