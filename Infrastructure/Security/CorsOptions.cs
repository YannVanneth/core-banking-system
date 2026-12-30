namespace CoreBankingSystem.Infrastructure.Security;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "CoreBankingCors";

    public string[] AllowedOrigins { get; init; } = [];
}
