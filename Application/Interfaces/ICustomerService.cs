using CoreBankingSystem.Application.Common;
using CoreBankingSystem.Application.Common.Dtos;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Interfaces;

public interface ICustomerService
{
    Task<PagedResult<CustomerResponse>> GetAllAsync(
        int page,
        int pageSize,
        CustomerStatus? status,
        string? search,
        CancellationToken cancellationToken = default);

    Task<CustomerResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CustomerResponse?> GetByCustomerNumberAsync(string customerNumber, CancellationToken cancellationToken = default);

    Task<CustomerResponse> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);

    Task<CustomerResponse?> UpdateProfileAsync(
        Guid id,
        UpdateCustomerProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<CustomerResponse?> UpdateContactInfoAsync(
        Guid id,
        UpdateCustomerContactRequest request,
        CancellationToken cancellationToken = default);

    Task<CustomerResponse?> ActivateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CustomerResponse?> SuspendAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CustomerResponse?> CloseAsync(Guid id, CancellationToken cancellationToken = default);
}
