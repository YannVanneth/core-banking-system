namespace CoreBankingSystem.Domain.Exceptions;

/// <summary>
/// Raised when an authenticated user lacks permission or resource ownership for an operation.
/// </summary>
public sealed class ForbiddenException(string message) : Exception(message);
