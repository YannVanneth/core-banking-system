using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Application.Interfaces;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Features;

public class CustomerService : ICustomerService
{
    public Task<PagedResult<CustomerResponse>> GetAllAsync(
        int page,
        int pageSize,
        CustomerStatus? status,
        string? search,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CustomerResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CustomerResponse?> GetByCustomerNumberAsync(string customerNumber, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CustomerResponse> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CustomerResponse?> UpdateProfileAsync(
        Guid id,
        UpdateCustomerProfileRequest request,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CustomerResponse?> UpdateContactInfoAsync(
        Guid id,
        UpdateCustomerContactRequest request,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CustomerResponse?> ActivateAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CustomerResponse?> SuspendAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public Task<CustomerResponse?> CloseAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
