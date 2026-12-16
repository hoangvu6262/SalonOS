namespace SalonOS.Application.Abstractions.Authentication;

public sealed record Credential(Guid Id, string PasswordHash);

public interface ICredentialStore
{
    Task<Credential?> FindAsync(string email, CancellationToken cancellationToken);
    Task ReplaceAsync(Guid accountId, string passwordHash, CancellationToken cancellationToken);
}

public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string password, string? storedHash);
}
