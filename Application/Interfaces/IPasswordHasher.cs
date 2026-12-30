namespace CoreBankingSystem.Application.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);

    /// <summary>
    /// Executes a constant-cost dummy verification to mitigate timing-based user enumeration.
    /// </summary>
    void VerifyDummy(string password);
}
