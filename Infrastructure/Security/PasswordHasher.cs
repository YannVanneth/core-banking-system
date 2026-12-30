using System.Security.Cryptography;
using CoreBankingSystem.Application.Interfaces;

namespace CoreBankingSystem.Infrastructure.Security;

/// <summary>
/// PBKDF2-HMAC-SHA512 password hasher with OWASP-recommended iteration count and constant-time verification.
/// Format: v1.&lt;iterations&gt;.&lt;base64Salt&gt;.&lt;base64Hash&gt;
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const string FormatVersion = "v1";
    private const int SaltSizeBytes = 16;
    private const int KeySizeBytes = 32;
    private const int Iterations = 210_000;

    private static readonly string DummyHash = HashInternal("CoreBanking!Dummy#Password123");

    public string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        return HashInternal(password);
    }

    public bool Verify(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        var parts = passwordHash.Split('.');
        if (parts.Length != 4 || !string.Equals(parts[0], FormatVersion, StringComparison.Ordinal))
        {
            return false;
        }

        if (!int.TryParse(parts[1], out var iterations) || iterations < 100_000)
        {
            return false;
        }

        byte[] salt;
        byte[] expectedHash;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expectedHash = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            return false;
        }

        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            iterations,
            HashAlgorithmName.SHA512,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }

    public void VerifyDummy(string password)
    {
        _ = Verify(string.IsNullOrEmpty(password) ? "dummy" : password, DummyHash);
    }

    private static string HashInternal(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            Iterations,
            HashAlgorithmName.SHA512,
            KeySizeBytes);

        return $"{FormatVersion}.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }
}
