using Microsoft.EntityFrameworkCore;
using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;
using SalonOS.Application.Employees;
using SalonOS.Application.Employees.Invitations;
using SalonOS.Infrastructure.Persistence.Entities.Authentication;
using SalonOS.Infrastructure.Persistence.Entities.Employees;

namespace SalonOS.Infrastructure.Persistence.Employees;

internal sealed class EmployeeInvitationStore(SalonOSDbContext db) : IEmployeeInvitationStore
{
    public async Task<OperationResult<InvitationContext>> ReadAsync(string tokenHash, DateTimeOffset now,
        CancellationToken ct)
    {
        var context = await (from invitation in db.EmployeeInvitations.AsNoTracking()
                             join employee in db.Employees.AsNoTracking()
                               on new { invitation.OrganizationId, Id = invitation.EmployeeId }
                               equals new { employee.OrganizationId, employee.Id }
                             join account in db.Accounts.AsNoTracking() on invitation.AccountId equals account.Id
                             join organization in db.Organizations.AsNoTracking()
                               on invitation.OrganizationId equals organization.Id
                             where invitation.TokenHash == tokenHash && invitation.AcceptedAt == null &&
                                   invitation.RevokedAt == null && invitation.ExpiresAt > now
                             select new InvitationContext(Mask(account.Email), employee.FullName,
                                 organization.Name, invitation.ExpiresAt)).SingleOrDefaultAsync(ct);
        return context is null
            ? OperationResult<InvitationContext>.Failure(EmployeeInvitationErrors.Invalid)
            : OperationResult<InvitationContext>.Success(context);
    }

    public async Task<OperationResult<bool>> AcceptAsync(string tokenHash, string passwordHash,
        DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var invitation = await db.EmployeeInvitations.FromSqlInterpolated($"""
            SELECT * FROM public.employee_invitations WHERE token_hash = {tokenHash} FOR UPDATE
            """).SingleOrDefaultAsync(ct);
        if (invitation is null || invitation.AcceptedAt is not null || invitation.RevokedAt is not null ||
            invitation.ExpiresAt <= now)
            return OperationResult<bool>.Failure(EmployeeInvitationErrors.Invalid);
        var existing = await db.AccountCredentials.SingleOrDefaultAsync(x => x.AccountId == invitation.AccountId, ct);
        if (existing is not null)
        {
            await db.LoginSessions.Where(x => x.CredentialId == existing.Id).ExecuteDeleteAsync(ct);
            db.AccountCredentials.Remove(existing);
        }
        db.AccountCredentials.Add(new AccountCredentialEntity(Guid.NewGuid(), invitation.AccountId, passwordHash));
        db.Entry(invitation).Property(x => x.AcceptedAt).CurrentValue = now;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return OperationResult<bool>.Success(true);
    }

    public async Task<OperationResult<bool>> ResendAsync(Guid organizationId, Guid employeeId, string tokenHash,
        DateTimeOffset createdAt, DateTimeOffset expiresAt, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var employee = await db.Employees.AsNoTracking().SingleOrDefaultAsync(x =>
            x.OrganizationId == organizationId && x.Id == employeeId, ct);
        if (employee is null) return OperationResult<bool>.Failure(EmployeeErrors.NotFound);
        var accountId = await db.OrganizationMembers.Where(x => x.OrganizationId == organizationId &&
            x.Id == employee.MemberId).Select(x => x.AccountId).SingleAsync(ct);
        await db.EmployeeInvitations.Where(x => x.OrganizationId == organizationId && x.EmployeeId == employeeId &&
            x.AcceptedAt == null && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, createdAt), ct);
        db.EmployeeInvitations.Add(new EmployeeInvitationEntity(organizationId, Guid.NewGuid(), employeeId,
            accountId, tokenHash, expiresAt, createdAt, null, null));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return OperationResult<bool>.Success(true);
    }

    private static string Mask(string email)
    {
        var separator = email.IndexOf('@');
        if (separator <= 1) return $"*{email[separator..]}";
        return $"{email[0]}{new string('*', Math.Min(separator - 1, 4))}{email[separator..]}";
    }
}
