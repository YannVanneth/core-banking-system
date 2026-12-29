using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Features;

public class BankAccountService : IBankAccountService
{
    public Task<PagedResult<BankAccountResponse>> GetAllAsync(
        int page,
        int pageSize,
        Guid? customerId,
        AccountStatus? status,
        AccountType? accountType,
        Currency? currency,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<BankAccountResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<BankAccountResponse?> GetByAccountNumberAsync(string accountNumber, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<AccountBalanceResponse?> GetBalanceAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<BankAccountResponse> OpenAccountAsync(OpenBankAccountRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<BankAccountResponse?> FreezeAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<BankAccountResponse?> UnfreezeAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<BankAccountResponse?> BlockAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<BankAccountResponse?> CloseAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
