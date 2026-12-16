using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Authentication;
using SalonOS.Application.Authentication.RestoreSession;

namespace SalonOS.Infrastructure.Persistence.Authentication;

internal sealed class SessionStore(SalonOSDbContext db) : ISessionStore
{
    public async Task<bool> CreateAsync(Guid credentialId, string tokenHash, DateTimeOffset expiresAt,
        CancellationToken cancellationToken)
    {
        await db.LoginSessions.Where(s => s.ExpiresAt <= DateTimeOffset.UtcNow)
            .ExecuteDeleteAsync(cancellationToken);

        // A password reset between verification and insertion must not issue a new session.
        return await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO public.login_sessions (token_hash, credential_id, expires_at)
            SELECT {tokenHash}, c.id, {expiresAt}
            FROM public.account_credentials c
            WHERE c.id = {credentialId} AND EXISTS (
                SELECT 1 FROM public.organization_members m WHERE m.account_id = c.account_id AND m.is_active
            )
            FOR KEY SHARE OF c
            """, cancellationToken) == 1;
    }

    public async Task<SessionSnapshot?> ReadAsync(string tokenHash, CancellationToken cancellationToken)
    {
        var rows = await (
            from session in db.LoginSessions
            join credential in db.AccountCredentials on session.CredentialId equals credential.Id
            join account in db.Accounts on credential.AccountId equals account.Id
            join member in db.OrganizationMembers on account.Id equals member.AccountId
            join organization in db.Organizations on member.OrganizationId equals organization.Id
            where session.TokenHash == tokenHash && session.ExpiresAt > DateTimeOffset.UtcNow && member.IsActive
            orderby organization.Name, organization.Id
            select new
            {
                account.Id, account.Email, session.ExpiresAt,
                Organization = new AccessibleOrganization(organization.Id, organization.Name, member.Id)
            }).ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return null;

        var first = rows[0];
        return new(first.Id, first.Email, first.ExpiresAt, rows.Select(row => row.Organization).ToArray());
    }

    public Task RevokeAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.LoginSessions.Where(session => session.TokenHash == tokenHash).ExecuteDeleteAsync(cancellationToken);
}
