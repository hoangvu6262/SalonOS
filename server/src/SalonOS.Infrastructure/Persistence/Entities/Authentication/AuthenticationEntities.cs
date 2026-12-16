namespace SalonOS.Infrastructure.Persistence.Entities.Authentication;

public sealed record AccountCredentialEntity(Guid Id, Guid AccountId, string PasswordHash);
public sealed record LoginSessionEntity(string TokenHash, Guid CredentialId, DateTimeOffset ExpiresAt);
