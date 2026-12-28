using System.Text.RegularExpressions;
using CoreBankingSystem.Domain.Enums;
using CoreBankingSystem.Domain.Exceptions;

namespace CoreBankingSystem.Domain.Entities;

public sealed partial class Customer : BaseEntity
{
    private readonly List<BankAccount> _accounts = [];

    public string CustomerNumber { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public DateOnly? DateOfBirth { get; private set; }
    public string? NationalId { get; private set; }
    public CustomerStatus Status { get; private set; }

    public IReadOnlyCollection<BankAccount> Accounts => _accounts.AsReadOnly();

    // Required by EF Core
    private Customer()
    {
    }

    public Customer(
        string customerNumber,
        string fullName,
        string email,
        string phoneNumber,
        DateOnly? dateOfBirth = null,
        string? nationalId = null)
    {
        CustomerNumber = ValidateCustomerNumber(customerNumber);
        FullName = ValidateFullName(fullName);
        Email = ValidateEmail(email);
        PhoneNumber = ValidatePhoneNumber(phoneNumber);
        DateOfBirth = dateOfBirth;
        NationalId = string.IsNullOrWhiteSpace(nationalId) ? null : nationalId.Trim();
        Status = CustomerStatus.PendingVerification;
    }

    public void UpdateContactInfo(string email, string phoneNumber)
    {
        EnsureNotClosed("update contact information");
        Email = ValidateEmail(email);
        PhoneNumber = ValidatePhoneNumber(phoneNumber);
        Touch();
    }

    public void UpdateProfile(string fullName, DateOnly? dateOfBirth, string? nationalId)
    {
        EnsureNotClosed("update profile");
        FullName = ValidateFullName(fullName);
        DateOfBirth = dateOfBirth;
        NationalId = string.IsNullOrWhiteSpace(nationalId) ? null : nationalId.Trim();
        Touch();
    }

    public void Activate()
    {
        if (Status == CustomerStatus.Closed)
            throw new DomainException("Cannot activate a closed customer.");

        Status = CustomerStatus.Active;
        Touch();
    }

    public void Suspend()
    {
        if (Status != CustomerStatus.Active)
            throw new DomainException($"Cannot suspend customer while status is '{Status}'.");

        Status = CustomerStatus.Suspended;
        Touch();
    }

    public void Close()
    {
        if (Status == CustomerStatus.Closed)
            throw new DomainException("Customer is already closed.");

        if (_accounts.Any(a => a.Status != AccountStatus.Closed))
            throw new DomainException("Cannot close customer while non-closed bank accounts exist.");

        Status = CustomerStatus.Closed;
        Touch();
    }

    private void EnsureNotClosed(string operation)
    {
        if (Status == CustomerStatus.Closed)
            throw new DomainException($"Cannot {operation} for a closed customer.");
    }

    private static string ValidateCustomerNumber(string value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (!CustomerNumberRegex().IsMatch(trimmed))
            throw new DomainException("Customer number must be 8 to 20 numeric digits.");

        return trimmed;
    }

    private static string ValidateFullName(string value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length is < 2 or > 100 || !FullNameRegex().IsMatch(trimmed))
            throw new DomainException("Full name must be 2 to 100 characters and contain only letters, spaces, hyphens, apostrophes, or periods.");

        return trimmed;
    }

    private static string ValidateEmail(string value)
    {
        var trimmed = value?.Trim().ToLowerInvariant() ?? string.Empty;
        if (trimmed.Length is < 5 or > 254 || !EmailRegex().IsMatch(trimmed))
            throw new DomainException("A valid email address is required.");

        return trimmed;
    }

    private static string ValidatePhoneNumber(string value)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (!PhoneRegex().IsMatch(trimmed))
            throw new DomainException("Phone number must be 7 to 20 characters and contain only digits, spaces, '+', '-', or parentheses.");

        return trimmed;
    }

    [GeneratedRegex(@"^[0-9]{8,20}$")]
    private static partial Regex CustomerNumberRegex();

    [GeneratedRegex(@"^[\p{L}\s'.-]+$")]
    private static partial Regex FullNameRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^\+?[0-9\s\-()]{7,20}$")]
    private static partial Regex PhoneRegex();
}
