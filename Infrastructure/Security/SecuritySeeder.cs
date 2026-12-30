using CoreBankingSystem.Application.Common.Security;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Entities;
using CoreBankingSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CoreBankingSystem.Infrastructure.Security;

/// <summary>
/// Optionally seeds an initial Admin user when Security:BootstrapAdmin:Enabled is true.
/// Safe by default: does nothing when disabled or when an Admin already exists.
/// </summary>
public static class SecuritySeeder
{
    public static async Task SeedBootstrapAdminAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<BootstrapAdminOptions>>().Value;

        if (!options.Enabled)
        {
            return;
        }

        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(SecuritySeeder));

        if (string.IsNullOrWhiteSpace(options.Email) || string.IsNullOrWhiteSpace(options.Password))
        {
            logger.LogWarning("Security:BootstrapAdmin is enabled but Email or Password is missing. Skipping seed.");
            return;
        }

        var dbContext = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var normalizedEmail = options.Email.Trim().ToLowerInvariant();
        var adminExists = await dbContext.Users
            .AsNoTracking()
            .AnyAsync(u => u.Email == normalizedEmail || u.Role == UserRole.Admin, cancellationToken);

        if (adminExists)
        {
            return;
        }

        PasswordPolicy.Validate(options.Password);

        var admin = new User(
            email: normalizedEmail,
            fullName: string.IsNullOrWhiteSpace(options.FullName) ? "System Administrator" : options.FullName,
            passwordHash: passwordHasher.Hash(options.Password),
            role: UserRole.Admin);

        dbContext.Users.Add(admin);
        dbContext.AuditLogs.Add(new AuditLog(
            entityName: nameof(User),
            entityId: admin.Id,
            action: "BootstrapAdminSeeded",
            performedBy: "system",
            details: $"Email={admin.Email}, Role={admin.Role}"));

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Bootstrapped initial Admin user {Email}.", admin.Email);
    }
}
