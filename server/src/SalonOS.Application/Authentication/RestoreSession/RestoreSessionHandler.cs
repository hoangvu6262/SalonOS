using SalonOS.Application.Abstractions.Authentication;

namespace SalonOS.Application.Authentication.RestoreSession;

public sealed record AccessibleOrganization(Guid Id, string Name, Guid MemberId);

public sealed record SessionSnapshot(Guid AccountId, string Email, DateTimeOffset ExpiresAt,
    IReadOnlyList<AccessibleOrganization> Organizations);

public sealed class RestoreSessionHandler(ISessionStore sessions)
{
    public async Task<SessionSnapshot?> HandleAsync(string token, CancellationToken cancellationToken)
    {
        if (!SessionToken.HasExpectedLength(token))
            return null;

        var hash = SessionToken.Hash(token);
        var session = await sessions.ReadAsync(hash, cancellationToken);
        if (session is null)
            await sessions.RevokeAsync(hash, cancellationToken);

        return session;
    }
}
