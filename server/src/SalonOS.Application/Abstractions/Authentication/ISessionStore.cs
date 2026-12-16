using SalonOS.Application.Authentication.RestoreSession;

namespace SalonOS.Application.Abstractions.Authentication;

public interface ISessionStore
{
    Task<bool> CreateAsync(Guid credentialId, string tokenHash, DateTimeOffset expiresAt,
        CancellationToken cancellationToken);
    Task<SessionSnapshot?> ReadAsync(string tokenHash, CancellationToken cancellationToken);
    Task RevokeAsync(string tokenHash, CancellationToken cancellationToken);
}
