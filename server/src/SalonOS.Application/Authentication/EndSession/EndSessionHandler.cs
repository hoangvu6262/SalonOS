using SalonOS.Application.Abstractions.Authentication;

namespace SalonOS.Application.Authentication.EndSession;

public sealed class EndSessionHandler(ISessionStore sessions)
{
    public Task HandleAsync(string? token, CancellationToken cancellationToken) =>
        token is null ? Task.CompletedTask : sessions.RevokeAsync(SessionToken.Hash(token), cancellationToken);
}
