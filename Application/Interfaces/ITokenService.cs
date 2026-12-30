using CoreBankingSystem.Domain.Entities;

namespace CoreBankingSystem.Application.Interfaces;

public sealed record GeneratedAccessToken(string Token, DateTimeOffset ExpiresAt);
public sealed record GeneratedRefreshToken(string RawToken, string TokenHash, DateTimeOffset ExpiresAt);

public interface ITokenService
{
    GeneratedAccessToken GenerateAccessToken(User user);
    GeneratedRefreshToken GenerateRefreshToken();
    string HashRefreshToken(string rawToken);
}
