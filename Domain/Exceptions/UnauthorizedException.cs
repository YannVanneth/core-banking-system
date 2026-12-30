namespace CoreBankingSystem.Domain.Exceptions;

/// <summary>
/// Raised when authentication fails or credentials/tokens are invalid.
/// </summary>
public sealed class UnauthorizedException(string message) : Exception(message);
