using SalonOS.Application.Abstractions.Authentication;
using SalonOS.Application.Authentication.RestoreSession;
using SalonOS.Domain.Authentication;

namespace SalonOS.Application.Authentication.SignIn;

public sealed record SignInResult(string Token, SessionSnapshot Session);

public sealed class SignInHandler(ICredentialStore credentials, IPasswordService passwords,
    ISessionStore sessions, TimeProvider clock)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    public async Task<SignInResult?> HandleAsync(string email, string password, string? previousToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email) || !PasswordPolicy.IsValid(password))
            return null;

        var credential = await credentials.FindAsync(AccountEmail.Normalize(email), cancellationToken);
        if (!passwords.Verify(password, credential?.PasswordHash) || credential is null)
            return null;

        var token = SessionToken.Generate();
        var hash = SessionToken.Hash(token);
        if (!await sessions.CreateAsync(credential.Id, hash, clock.GetUtcNow() + Lifetime, cancellationToken))
            return null;

        var session = await sessions.ReadAsync(hash, cancellationToken);
        if (session is null)
        {
            await sessions.RevokeAsync(hash, cancellationToken);
            return null;
        }

        if (previousToken is not null)
            await sessions.RevokeAsync(SessionToken.Hash(previousToken), cancellationToken);

        return new(token, session);
    }
}
