using System.ComponentModel.DataAnnotations;
using CoreBankingSystem.Domain.Enums;

namespace CoreBankingSystem.Application.Common.Dtos;

public sealed record CustomerResponse(
    Guid Id,
    string CustomerNumber,
    string FullName,
    string Email,
    string PhoneNumber,
    DateOnly? DateOfBirth,
    string? NationalId,
    CustomerStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record CreateCustomerRequest(
    [property: Required, StringLength(100, MinimumLength = 2)]
    string FullName,
    [property: Required, EmailAddress, StringLength(254, MinimumLength = 5)]
    string Email,
    [property: Required, StringLength(20, MinimumLength = 7)]
    string PhoneNumber,
    DateOnly? DateOfBirth = null,
    [property: StringLength(50)]
    string? NationalId = null);

public sealed record UpdateCustomerProfileRequest(
    [property: Required, StringLength(100, MinimumLength = 2)]
    string FullName,
    DateOnly? DateOfBirth = null,
    [property: StringLength(50)]
    string? NationalId = null);

public sealed record UpdateCustomerContactRequest(
    [property: Required, EmailAddress, StringLength(254, MinimumLength = 5)]
    string Email,
    [property: Required, StringLength(20, MinimumLength = 7)]
    string PhoneNumber);
