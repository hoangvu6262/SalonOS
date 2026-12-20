using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;
using SalonOS.Application.Employees;
using SalonOS.Domain.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Employees;

internal sealed class EmployeeStore(SalonOSDbContext db, TimeProvider clock) : IEmployeeStore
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

            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO public.organization_employee_counters(organization_id, next_value)
                VALUES ({organizationId}, 1)
                ON CONFLICT (organization_id) DO NOTHING
                """, ct);
            var counter = db.OrganizationEmployeeCounters.FromSqlInterpolated($"""
                SELECT * FROM public.organization_employee_counters
                WHERE organization_id = {organizationId}
                FOR UPDATE
                """).AsEnumerable().Single();
            var sequence = counter.NextValue;
            db.Entry(counter).Property(x => x.NextValue).CurrentValue = sequence + 1;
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

    public async Task<OperationResult<EmployeeDirectoryItem>> UpdateAsync(Guid organizationId, Guid employeeId,
        UpdateEmployeeCommand command, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var employee = await LockEmployee(organizationId, employeeId, ct);
        if (employee is null) return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.NotFound);
        if (employee.Version != command.ExpectedVersion)
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.StaleVersion);
        db.Entry(employee).Property(x => x.FullName).CurrentValue = command.FullName;
        db.Entry(employee).Property(x => x.Phone).CurrentValue = command.Phone;
        IncrementVersion(employee);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetAsync(organizationId, employeeId, ct);
    }

    public async Task<OperationResult<EmployeeDirectoryItem>> ChangeBranchesAsync(Guid organizationId,
        Guid employeeId, ChangeEmployeeBranchesCommand command, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var employee = await LockEmployee(organizationId, employeeId, ct);
        if (employee is null) return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.NotFound);
        if (employee.Version != command.ExpectedVersion)
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.StaleVersion);
        var date = command.EffectiveFrom;
        if ((date < employee.StartDate && !command.AdvanceStartDate) || employee.TerminationDate is not null)
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.Field(
                "effectiveFrom", "employees.assignment_outside_employment"));
        var zones = await db.Branches.Where(x => x.OrganizationId == organizationId && command.BranchIds.Contains(x.Id))
            .Select(x => x.TimeZone).ToListAsync(ct);
        if (zones.Count != command.BranchIds.Count)
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.InvalidBranch);
        var now = clock.GetUtcNow();
        if (zones.Any(zone => date < DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, zone).DateTime)))
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.Field(
                "effectiveFrom", "employees.assignment_in_past"));

        var assignments = await db.EmployeeBranchAssignments.Where(x => x.OrganizationId == organizationId &&
            x.EmployeeId == employeeId && (x.EffectiveTo == null || x.EffectiveTo >= date))
            .OrderBy(x => x.EffectiveFrom).ToListAsync(ct);
        var active = assignments.Where(x => x.EffectiveFrom <= date).ToArray();
        if (active.Select(x => x.BranchId).ToHashSet().SetEquals(command.BranchIds))
            return await GetAsync(organizationId, employeeId, ct);

        if (date < employee.StartDate)
            db.Entry(employee).Property(x => x.StartDate).CurrentValue = date;

        // A transfer on the first day has no prior period to close.
        if (active.Length == 1 && active[0].EffectiveFrom == date && command.BranchIds.Count == 1)
            db.Entry(active[0]).Property(x => x.BranchId).CurrentValue = command.BranchIds[0];

        foreach (var current in active.Where(x => x.EffectiveFrom < date && !command.BranchIds.Contains(x.BranchId)))
            db.Entry(current).Property(x => x.EffectiveTo).CurrentValue = date.AddDays(-1);

        // Keep later transfers intact. If the next assignment is the requested one, bring it forward in place.
        var nextDate = assignments.FirstOrDefault(x => x.EffectiveFrom > date)?.EffectiveFrom;
        foreach (var branchId in command.BranchIds.Except(active.Select(x => x.BranchId)))
        {
            var scheduled = assignments.FirstOrDefault(x => x.BranchId == branchId && x.EffectiveFrom == nextDate);
            if (scheduled is not null)
                db.Entry(scheduled).Property(x => x.EffectiveFrom).CurrentValue = date;
            else
                db.EmployeeBranchAssignments.Add(new(organizationId, Guid.NewGuid(), employeeId,
                    branchId, date, nextDate?.AddDays(-1)));
        }
        IncrementVersion(employee);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return await GetAsync(organizationId, employeeId, ct);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: "23P01" })
        {
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.Overlap);
        }
    }

    public async Task<IReadOnlyList<EmployeeCompensationView>> ListCompensationAsync(Guid organizationId,
        Guid employeeId, CancellationToken ct) => await (
        from assignment in db.EmployeeCompensationAssignments.AsNoTracking()
        join code in db.PayrollCodes.AsNoTracking()
            on new { assignment.OrganizationId, Id = assignment.PayrollCodeId }
            equals new { code.OrganizationId, code.Id }
        join revision in db.PayrollCodeRevisions.AsNoTracking()
            on new { assignment.OrganizationId, PayrollCodeId = assignment.PayrollCodeId,
                Id = assignment.PayrollRateRevisionId }
            equals new { revision.OrganizationId, revision.PayrollCodeId, revision.Id }
        where assignment.OrganizationId == organizationId && assignment.EmployeeId == employeeId
        orderby assignment.EffectiveFrom descending
        select new EmployeeCompensationView(assignment.Id, code.Id, code.Code,
            code.EmploymentType.ToString(), revision.Id, revision.Currency, revision.MonthlyAmount,
            revision.HourlyAmount, assignment.EffectiveFrom, assignment.EffectiveTo,
            assignment.TravelAllowance)).ToArrayAsync(ct);

    public async Task<OperationResult<EmployeeCompensationView>> ChangeCompensationAsync(Guid organizationId,
        Guid employeeId, ChangeEmployeeCompensationCommand command, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var employee = await LockEmployee(organizationId, employeeId, ct);
        if (employee is null) return OperationResult<EmployeeCompensationView>.Failure(EmployeeErrors.NotFound);
        if (employee.Version != command.ExpectedVersion)
            return OperationResult<EmployeeCompensationView>.Failure(EmployeeErrors.StaleVersion);
        if (command.EffectiveFrom < employee.StartDate ||
            employee.TerminationDate is not null && command.EffectiveFrom > employee.TerminationDate)
            return OperationResult<EmployeeCompensationView>.Failure(EmployeeErrors.Field(
                "effectiveFrom", "employees.assignment_outside_employment"));
        var rate = await (from code in db.PayrollCodes
                          join revision in db.PayrollCodeRevisions
                            on new { code.OrganizationId, PayrollCodeId = code.Id }
                            equals new { revision.OrganizationId, revision.PayrollCodeId }
                          where code.OrganizationId == organizationId && code.Id == command.PayrollCodeId &&
                                revision.Id == command.RevisionId
                          select new { code.IsActive, revision.EffectiveFrom }).SingleOrDefaultAsync(ct);
        if (rate is null || rate.EffectiveFrom > command.EffectiveFrom)
            return OperationResult<EmployeeCompensationView>.Failure(EmployeeErrors.InvalidPayrollRevision);
        if (!rate.IsActive)
            return OperationResult<EmployeeCompensationView>.Failure(EmployeeErrors.InactivePayrollCode);

        var priorDate = command.EffectiveFrom.AddDays(-1);
        await db.EmployeeCompensationAssignments.Where(x => x.OrganizationId == organizationId &&
            x.EmployeeId == employeeId && x.EffectiveFrom < command.EffectiveFrom &&
            (x.EffectiveTo == null || x.EffectiveTo >= command.EffectiveFrom))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.EffectiveTo, priorDate), ct);
        var id = Guid.NewGuid();
        db.EmployeeCompensationAssignments.Add(new(organizationId, id, employeeId, command.PayrollCodeId,
            command.RevisionId, command.EffectiveFrom, employee.TerminationDate, command.TravelAllowance));
        IncrementVersion(employee);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            var result = await ListCompensationAsync(organizationId, employeeId, ct);
            return OperationResult<EmployeeCompensationView>.Success(result.Single(x => x.Id == id));
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: "23P01" })
        {
            return OperationResult<EmployeeCompensationView>.Failure(EmployeeErrors.Overlap);
        }
    }

    public async Task<OperationResult<EmployeeDirectoryItem>> TerminateAsync(Guid organizationId,
        Guid employeeId, TerminateEmployeeCommand command, DateTimeOffset now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var employee = await LockEmployee(organizationId, employeeId, ct);
        if (employee is null) return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.NotFound);
        if (employee.Version != command.ExpectedVersion)
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.StaleVersion);
        if (command.TerminationDate < employee.StartDate)
            return OperationResult<EmployeeDirectoryItem>.Failure(EmployeeErrors.Field(
                "terminationDate", "employees.termination_before_start"));
        db.Entry(employee).Property(x => x.TerminationDate).CurrentValue = command.TerminationDate;
        IncrementVersion(employee);
        await db.EmployeeBranchAssignments.Where(x => x.OrganizationId == organizationId &&
            x.EmployeeId == employeeId && (x.EffectiveTo == null || x.EffectiveTo > command.TerminationDate))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.EffectiveTo, command.TerminationDate), ct);
        await db.EmployeeCompensationAssignments.Where(x => x.OrganizationId == organizationId &&
            x.EmployeeId == employeeId && (x.EffectiveTo == null || x.EffectiveTo > command.TerminationDate))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.EffectiveTo, command.TerminationDate), ct);
        await db.EmployeeInvitations.Where(x => x.OrganizationId == organizationId && x.EmployeeId == employeeId &&
            x.AcceptedAt == null && x.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAt, now), ct);
        var member = await db.OrganizationMembers.SingleAsync(x => x.OrganizationId == organizationId &&
            x.Id == employee.MemberId, ct);
        db.Entry(member).Property(x => x.IsActive).CurrentValue = false;
        var credentialIds = from credential in db.AccountCredentials
                            where credential.AccountId == member.AccountId
                            select credential.Id;
        await db.LoginSessions.Where(x => credentialIds.Contains(x.CredentialId)).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetAsync(organizationId, employeeId, ct);
    }

    private Task<EmployeeEntity?> LockEmployee(Guid organizationId, Guid employeeId, CancellationToken ct) =>
        db.Employees.FromSqlInterpolated($"""
            SELECT * FROM public.employees
            WHERE organization_id = {organizationId} AND id = {employeeId}
            FOR UPDATE
            """).SingleOrDefaultAsync(ct);

    private void IncrementVersion(EmployeeEntity employee) =>
        db.Entry(employee).Property(x => x.Version).CurrentValue = employee.Version + 1;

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
