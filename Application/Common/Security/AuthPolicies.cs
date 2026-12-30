using CoreBankingSystem.Domain.Enums;
using CoreBankingSystem.Domain.Exceptions;

namespace CoreBankingSystem.Application.Common.Security;

public static class AuthPolicies
{
    public const string RequireAdmin = "RequireAdmin";
    public const string RequireStaff = "RequireStaff";
    public const string RequireAuthenticated = "RequireAuthenticated";
}

public static class AuthRoles
{
    public const string Admin = nameof(UserRole.Admin);
    public const string Teller = nameof(UserRole.Teller);
    public const string Customer = nameof(UserRole.Customer);
}

public static class CustomClaimTypes
{
    public const string CustomerId = "customer_id";
}

public static class PasswordPolicy
{
    public const int MinimumLength = 12;
    public const int MaximumLength = 128;

    public static void Validate(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinimumLength || password.Length > MaximumLength)
        {
            throw new DomainException(
                $"Password must be between {MinimumLength} and {MaximumLength} characters long.");
        }

        var hasUpper = false;
        var hasLower = false;
        var hasDigit = false;
        var hasSpecial = false;

        foreach (var ch in password)
        {
            if (char.IsUpper(ch)) hasUpper = true;
            else if (char.IsLower(ch)) hasLower = true;
            else if (char.IsDigit(ch)) hasDigit = true;
            else if (!char.IsWhiteSpace(ch)) hasSpecial = true;
        }

        if (!hasUpper || !hasLower || !hasDigit || !hasSpecial)
        {
            throw new DomainException(
                "Password must contain at least one uppercase letter, one lowercase letter, one digit, and one special character.");
        }
    }
}
