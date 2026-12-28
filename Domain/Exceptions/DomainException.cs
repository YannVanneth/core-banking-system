namespace CoreBankingSystem.Domain.Exceptions;

/// <summary>
/// Base exception for domain invariant violations.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
