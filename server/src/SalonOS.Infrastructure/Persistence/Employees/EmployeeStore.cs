using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;
using SalonOS.Application.Employees;
using SalonOS.Domain.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Employees;

internal sealed class EmployeeStore(SalonOSDbContext db) : IEmployeeStore
{
    public async Task<IReadOnlyList<EmployeeDirectoryItem>> ListAsync(Guid organizationId, Guid? branchId,
        DateOnly effectiveOn, string search, bool? active, CancellationToken ct)
    {
        var normalized = search.ToLowerInvariant();
        var query =
            from employee in db.Employees.AsNoTracking()
            join member in db.OrganizationMembers.AsNoTracking()
                on new { employee.OrganizationId, Id = employee.MemberId }
                equals new { member.OrganizationId, member.Id }
            join account in db.Accounts.AsNoTracking() on member.AccountId equals account.Id
            where employee.OrganizationId == organizationId
            select new { employee, account.Email };
        if (normalized.Length != 0)
            query = query.Where(x => x.employee.EmployeeCode.ToLower().Contains(normalized) ||
                x.employee.FullName.ToLower().Contains(normalized) || x.Email.Contains(normalized) ||
                x.employee.Phone.ToLower().Contains(normalized));
        if (active is not null)
            query = query.Where(x => active.Value
                ? x.employee.StartDate <= effectiveOn &&
                  (x.employee.TerminationDate == null || x.employee.TerminationDate >= effectiveOn)
                : x.employee.TerminationDate != null && x.employee.TerminationDate < effectiveOn);
        if (branchId is not null)
            query = query.Where(x => db.EmployeeBranchAssignments.Any(branch =>
                branch.OrganizationId == organizationId && branch.EmployeeId == x.employee.Id &&
                branch.BranchId == branchId && branch.EffectiveFrom <= effectiveOn &&
                (branch.EffectiveTo == null || branch.EffectiveTo >= effectiveOn)));

        var rows = await query.OrderBy(x => x.employee.EmployeeCode).ToArrayAsync(ct);
        return await WithBranches(organizationId, rows.Select(x => (x.employee, x.Email)).ToArray(), ct);
    }

    public async Task<OperationResult<EmployeeDirectoryItem>> GetAsync(
        Guid organizationId, Guid employeeId, CancellationToken ct)
    {
        var row = await (from employee in db.Employees.AsNoTracking()
                         join member in db.OrganizationMembers.AsNoTracking()
                            on new { employee.OrganizationId, Id = employee.MemberId }
                            equals new { member.OrganizationId, member.Id }
                         join account in db.Accounts.AsNoTracking() on member.AccountId equals account.Id
                         where employee.OrganizationId == organizationId && employee.Id == employeeId
                         select new { employee, account.Email }).SingleOrDefaultAsync(ct);
        if (row is null) return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.NotFound);
        return OperationResult<EmployeeDirectoryItem>.Success(
            (await WithBranches(organizationId, [(row.employee, row.Email)], ct)).Single());
    }

    public async Task<OperationResult<EmployeeDirectoryItem>> CreateAsync(Guid organizationId,
        CreateEmployeeData data, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        try
        {
            if (await db.Accounts.AnyAsync(x => x.Email == data.Email, ct))
                return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.DuplicateEmail);
            var distinctBranches = data.Branches.Select(x => x.BranchId).Distinct().ToArray();
            if (distinctBranches.Length != data.Branches.Count ||
                await db.Branches.CountAsync(x => x.OrganizationId == organizationId && distinctBranches.Contains(x.Id), ct)
                    != distinctBranches.Length)
                return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.InvalidBranch);
            var rate = await (from code in db.PayrollCodes
                              join revision in db.PayrollCodeRevisions
                                on new { code.OrganizationId, PayrollCodeId = code.Id }
                                equals new { revision.OrganizationId, revision.PayrollCodeId }
                              where code.OrganizationId == organizationId &&
                                    code.Id == data.Compensation.PayrollCodeId &&
                                    revision.Id == data.Compensation.RevisionId
                              select new { code.IsActive, revision.EffectiveFrom }).SingleOrDefaultAsync(ct);
            if (rate is null || rate.EffectiveFrom > data.Compensation.EffectiveFrom)
                return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.InvalidPayrollRevision);
            if (!rate.IsActive)
                return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.InactivePayrollCode);

            var sequence = await db.Database.SqlQuery<long>($"""
                INSERT INTO public.organization_employee_counters(organization_id, next_value)
                VALUES ({organizationId}, 2)
                ON CONFLICT (organization_id) DO UPDATE
                SET next_value = public.organization_employee_counters.next_value + 1
                RETURNING next_value - 1 AS "Value"
                """).SingleAsync(ct);
            var accountId = Guid.NewGuid();
            var memberId = Guid.NewGuid();
            var employeeId = Guid.NewGuid();
            var employee = new EmployeeEntity(organizationId, employeeId, memberId, EmployeeCode.Format(sequence),
                data.FullName, data.Phone, data.StartDate, null, 1);
            db.Accounts.Add(new AccountEntity(accountId, data.Email));
            db.OrganizationMembers.Add(new OrganizationMemberEntity(organizationId, memberId, accountId, true));
            db.Employees.Add(employee);
            db.EmployeeBranchAssignments.AddRange(data.Branches.Select(branch =>
                new EmployeeBranchAssignmentEntity(organizationId, Guid.NewGuid(), employeeId,
                    branch.BranchId, branch.EffectiveFrom, null)));
            db.EmployeeCompensationAssignments.Add(new EmployeeCompensationEntity(organizationId, Guid.NewGuid(),
                employeeId, data.Compensation.PayrollCodeId, data.Compensation.RevisionId,
                data.Compensation.EffectiveFrom, null, data.Compensation.TravelAllowance));
            db.EmployeeInvitations.Add(new EmployeeInvitationEntity(organizationId, Guid.NewGuid(), employeeId,
                accountId, data.InvitationTokenHash, data.InvitationExpiresAt, data.InvitationCreatedAt, null, null));
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            var created = await GetAsync(organizationId, employeeId, ct);
            return created;
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: "23505" })
        {
            await transaction.RollbackAsync(ct);
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.DuplicateEmail);
        }
        catch (PostgresException error) when (error.SqlState is "23P01")
        {
            await transaction.RollbackAsync(ct);
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.Overlap);
        }
        catch (NpgsqlException error) when (error.IsTransient)
        {
            throw new DependencyUnavailableException("Employee storage is unavailable.", error);
        }
    }

    private async Task<IReadOnlyList<EmployeeDirectoryItem>> WithBranches(Guid organizationId,
        IReadOnlyList<(EmployeeEntity Employee, string Email)> rows, CancellationToken ct)
    {
        var ids = rows.Select(x => x.Employee.Id).ToArray();
        var branches = await (from assignment in db.EmployeeBranchAssignments.AsNoTracking()
                              join branch in db.Branches.AsNoTracking()
                                on new { assignment.OrganizationId, Id = assignment.BranchId }
                                equals new { branch.OrganizationId, branch.Id }
                              where assignment.OrganizationId == organizationId && ids.Contains(assignment.EmployeeId)
                              orderby assignment.EffectiveFrom, branch.Name
                              select new { assignment, branch.Name }).ToArrayAsync(ct);
        return rows.Select(row => new EmployeeDirectoryItem(row.Employee.Id, row.Employee.EmployeeCode,
            row.Employee.FullName, row.Email, row.Employee.Phone, row.Employee.StartDate,
            row.Employee.TerminationDate, row.Employee.Version,
            branches.Where(x => x.assignment.EmployeeId == row.Employee.Id)
                .Select(x => new EmployeeBranchView(x.assignment.Id, x.assignment.BranchId, x.Name,
                    x.assignment.EffectiveFrom, x.assignment.EffectiveTo)).ToArray())).ToArray();
    }
}
