using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Authentication;
using SalonOS.Infrastructure.Persistence.Entities.Authentication;

namespace SalonOS.Infrastructure.Persistence.Authentication;

internal sealed class CredentialStore(SalonOSDbContext db) : ICredentialStore
{
    public Task<Credential?> FindAsync(string email, CancellationToken cancellationToken) =>
        (from account in db.Accounts
         join credential in db.AccountCredentials on account.Id equals credential.AccountId
         where account.Email == email
         select new Credential(credential.Id, credential.PasswordHash)).SingleOrDefaultAsync(cancellationToken);

    public async Task ReplaceAsync(Guid accountId, string passwordHash, CancellationToken cancellationToken)
    {
        if (!await db.Accounts.AnyAsync(account => account.Id == accountId, cancellationToken))
            throw new ArgumentException("Unknown account.", nameof(accountId));

        var existing = await db.AccountCredentials.SingleOrDefaultAsync(c => c.AccountId == accountId, cancellationToken);
        if (existing is not null)
            db.AccountCredentials.Remove(existing);

        db.AccountCredentials.Add(new AccountCredentialEntity(Guid.NewGuid(), accountId, passwordHash));
        await db.SaveChangesAsync(cancellationToken);
    }
}
