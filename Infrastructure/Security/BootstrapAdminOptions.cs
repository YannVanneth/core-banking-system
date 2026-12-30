namespace CoreBankingSystem.Infrastructure.Security;

public sealed class BootstrapAdminOptions
{
    public const string SectionName = "Security:BootstrapAdmin";

    public bool Enabled { get; init; }
    public string Email { get; init; } = string.Empty;
    public string FullName { get; init; } = "System Administrator";
    public string Password { get; init; } = string.Empty;
}
