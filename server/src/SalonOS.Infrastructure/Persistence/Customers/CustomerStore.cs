using Microsoft.EntityFrameworkCore;
using Npgsql;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Common;
using SalonOS.Application.Customers;
using SalonOS.Domain.Customers;
using SalonOS.Infrastructure.Persistence.Entities.Customers;

namespace SalonOS.Infrastructure.Persistence.Customers;

public sealed class CustomerStore(SalonOSDbContext db, TimeProvider clock) : ICustomerStore
{
    private IQueryable<CustomerEntity> Rows(CustomerScope s) => db.Customers.AsNoTracking()
        .Where(x => x.OrganizationId == s.OrganizationId && x.BranchId == s.BranchId);

    private IQueryable<CustomerView> Project(CustomerScope s, IQueryable<CustomerEntity> rows) =>
        rows.OrderBy(x => x.FullName).ThenBy(x => x.Id).Select(x =>
            new CustomerView(x.Id, x.Code.ToString(), x.FullName, x.Phone, x.Email,
                s.Sources ? x.AcquisitionSourceId : null,
                db.Employees.Where(e => s.Employees && e.OrganizationId == s.OrganizationId &&
                    x.Assignments.Any(a => a.EmployeeId == e.Id))
                    .OrderBy(e => e.FullName).Select(e => new EmployeeOption(e.Id, e.EmployeeCode, e.FullName)).ToList()));

    public async Task<IReadOnlyList<CustomerView>> ListAsync(CustomerScope s, string search, CancellationToken ct)
    {
        var rows = Rows(s);
        if (search.Length > 0)
        {
            var term = search.ToLowerInvariant();
            var phone = CustomerContact.NormalizePhone(search);
            rows = rows.Where(x => x.FullName.ToLower().Contains(term) || x.Code.ToString().Contains(term)
                || (x.NormalizedEmail != null && x.NormalizedEmail.Contains(term))
                || (phone != null && phone != "" && x.NormalizedPhone != null && x.NormalizedPhone.Contains(phone)));
        }
        return await Project(s, rows).ToListAsync(ct);
    }

    public Task<CustomerView?> GetAsync(CustomerScope s, Guid id, CancellationToken ct) =>
        Project(s, Rows(s).Where(x => x.Id == id)).SingleOrDefaultAsync(ct);

    private IQueryable<CustomerEntity> Matches(CustomerScope s, CustomerContact contact)
    {
        var phone = contact.NormalizedPhone;
        var email = contact.NormalizedEmail;
        return Rows(s).Where(x => (phone != null && x.NormalizedPhone == phone)
            || (email != null && x.NormalizedEmail == email));
    }

    public async Task<CustomerMatch> MatchAsync(CustomerScope s, CustomerContact contact, CancellationToken ct)
    {
        var matches = await Project(s, Matches(s, contact)).ToListAsync(ct);
        return new(CustomerContact.Outcome(matches.Count), matches);
    }

    private IQueryable<EmployeeEntity> Eligible(CustomerScope s)
    {
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        return from e in db.Employees
               where e.OrganizationId == s.OrganizationId && e.StartDate <= today &&
                   (e.TerminationDate == null || e.TerminationDate >= today) &&
                   db.EmployeeBranchAssignments.Any(a => a.OrganizationId == s.OrganizationId &&
                       a.BranchId == s.BranchId && a.EmployeeId == e.Id && a.EffectiveFrom <= today &&
                       (a.EffectiveTo == null || a.EffectiveTo >= today))
               orderby e.FullName, e.Id
               select e;
    }

    public async Task<IReadOnlyList<EmployeeOption>> EmployeesAsync(CustomerScope s, CancellationToken ct) =>
        await Eligible(s).Select(e => new EmployeeOption(e.Id, e.EmployeeCode, e.FullName)).ToListAsync(ct);

    public async Task<OperationResult<Guid>> CreateAsync(CustomerScope s, NewCustomer input, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        if (await Matches(s, input.Contact).AnyAsync(ct))
            return OperationResult<Guid>.Failure(CustomerErrors.Conflict);
        if (input.AcquisitionSourceId is Guid source && !await db.CustomerSources.AnyAsync(x =>
            x.OrganizationId == s.OrganizationId && x.Id == source && x.IsActive, ct))
            return OperationResult<Guid>.Failure(CustomerErrors.Validation(new()
                { ["acquisitionSourceId"] = [CustomerErrors.InvalidSource] }));
        var ids = input.ResponsibleEmployeeIds;
        if (ids.Length > 0 && await Eligible(s).CountAsync(x => ids.Contains(x.Id), ct) != ids.Length)
            return OperationResult<Guid>.Failure(CustomerErrors.Validation(new()
                { ["responsibleEmployeeIds"] = [CustomerErrors.InvalidEmployees] }));

        var id = Guid.NewGuid();
        db.Customers.Add(new CustomerEntity
        {
            OrganizationId = s.OrganizationId, BranchId = s.BranchId, Id = id, FullName = input.FullName,
            Phone = input.Contact.DisplayPhone, Email = input.Contact.DisplayEmail,
            AcquisitionSourceId = input.AcquisitionSourceId,
            Assignments = ids.Select(employee => new CustomerEmployeeEntity(s.OrganizationId, s.BranchId, id, employee)).ToList()
        });
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return OperationResult<Guid>.Success(id);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "customers_phone_uidx" or "customers_email_uidx" })
        {
            await tx.RollbackAsync(ct);
            if (!await Matches(s, input.Contact).AnyAsync(ct)) throw;
            return OperationResult<Guid>.Failure(CustomerErrors.Conflict);
        }
    }
}
