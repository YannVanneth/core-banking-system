using CoreBankingSystem.Application.Features;
using CoreBankingSystem.Application.Interfaces;

namespace CoreBankingSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IBankAccountService, BankAccountService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<ILedgerService, LedgerService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        return services;
    }
}
