using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Interfaces;

public interface IBankAccountService
{
    Task<PagedResult<BankAccountResponse>> GetAllAsync(
        int page,
        int pageSize,
        Guid? customerId,
        AccountStatus? status,
        AccountType? accountType,
        Currency? currency,
        CancellationToken cancellationToken = default);

    Task<BankAccountResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BankAccountResponse?> GetByAccountNumberAsync(string accountNumber, CancellationToken cancellationToken = default);

    Task<AccountBalanceResponse?> GetBalanceAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BankAccountResponse> OpenAccountAsync(OpenBankAccountRequest request, CancellationToken cancellationToken = default);

    Task<BankAccountResponse?> FreezeAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BankAccountResponse?> UnfreezeAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BankAccountResponse?> BlockAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BankAccountResponse?> CloseAsync(Guid id, CancellationToken cancellationToken = default);
}
