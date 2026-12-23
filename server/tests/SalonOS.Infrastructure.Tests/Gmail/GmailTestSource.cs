using SalonOS.Infrastructure.Gmail;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Tests.Authorization;

namespace SalonOS.Infrastructure.Tests.Gmail;

internal static class GmailTestSource
{
    public static Guid Add(SalonOSDbContext db, AuthorizationScenario s, Guid id)
    {
        var source = Guid.NewGuid();
        db.CustomerSources.Add(new() { OrganizationId = s.OrganizationId, Id = source,
            Name = $"Test {source}", Note = "", Percentage = 0, FixedFee = 0 });
        db.GmailBookingSources.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id,
            Provider = SalonBoardMailPolicy.Code, CustomerSourceId = source, Enabled = true });
        db.GmailBranchMappings.Add(new() { OrganizationId = s.OrganizationId, ConnectionId = id,
            Provider = SalonBoardMailPolicy.Code, Id = Guid.NewGuid(), BranchId = s.BranchAId, SalonName = "A店" });
        return source;
    }

    public static async Task<Guid[]> AddComboAsync(SalonOSDbContext db, AuthorizationScenario s, Guid inbox,
        Guid? existingEmployee = null)
    {
        var org = s.OrganizationId;
        var branch = s.BranchAId;
        var employee = existingEmployee ?? Guid.NewGuid();
        if (existingEmployee == null)
        {
            var member = await s.AddDirectoryMemberAsync(true);
            db.Employees.Add(new(org, employee, member.MemberId, employee.ToString("N"), "Kim", "", new(2025, 1, 1), null, 1));
            db.EmployeeBranchAssignments.Add(new(org, Guid.NewGuid(), employee, branch, new(2025, 1, 1), null));
        }
        foreach (var day in new[] { DayOfWeek.Friday, DayOfWeek.Tuesday })
            db.EmployeeWorkingHours.Add(new() { OrganizationId = org, BranchId = branch, EmployeeId = employee,
                Weekday = (int)day, StartMinute = 540, EndMinute = 1080 });
        var mapping = Guid.NewGuid();
        db.GmailServiceMappings.Add(new() { OrganizationId = org, ConnectionId = inbox, Provider = SalonBoardMailPolicy.Code,
            BranchId = branch, Id = mapping, Label = "Test", NormalizedLabel = "Test" });
        Guid[] services = [Guid.NewGuid(), Guid.NewGuid()];
        foreach (var service in services)
        {
            db.Services.Add(new() { OrganizationId = org, Id = service, Code = "GEL", Name = "Gel", IsActive = true,
                DefaultMinutes = service == services[0] ? 60 : 30 });
            db.BranchServices.Add(new() { OrganizationId = org, BranchId = branch, ServiceId = service, Enabled = true,
                BufferMinutes = service == services[0] ? 10 : 15 });
            db.EmployeeServices.Add(new() { OrganizationId = org, BranchId = branch, EmployeeId = employee, ServiceId = service });
            db.GmailServiceMappingItems.Add(new() { OrganizationId = org, BranchId = branch, ConnectionId = inbox,
                Provider = SalonBoardMailPolicy.Code, MappingId = mapping, ServiceId = service });
        }
        return services;
    }
}
