using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Application.Tests.Authorization;

public sealed class DefaultRoleTemplatesTests
{
    [Fact]
    public void CeoHasEveryPermission()
    {
        Assert.Equal(PermissionCodes.All.Order(), DefaultRoleTemplates.Ceo.Permissions.Order());
        Assert.Contains(PermissionCodes.EmployeesViewCompensation, DefaultRoleTemplates.Ceo.Permissions);
        Assert.Contains(PermissionCodes.EmployeesEditCompensation, DefaultRoleTemplates.Ceo.Permissions);
    }

    [Fact]
    public void ManagerHasBranchOperationsButNoPayrollOrAdministration()
    {
        var manager = DefaultRoleTemplates.Manager;
        Assert.Contains(PermissionCodes.TimekeepingApprove, manager.Permissions);
        Assert.Contains(PermissionCodes.CustomersEdit, manager.Permissions);
        Assert.Contains(PermissionCodes.ExpensesApprove, manager.Permissions);
        Assert.DoesNotContain(manager.Permissions,
            code => code.StartsWith("payroll.", StringComparison.Ordinal));
        Assert.DoesNotContain(manager.Permissions,
            code => code.StartsWith("administration.", StringComparison.Ordinal));
        Assert.DoesNotContain(PermissionCodes.EmployeesViewCompensation, manager.Permissions);
        Assert.DoesNotContain(PermissionCodes.EmployeesEditCompensation, manager.Permissions);
    }

    [Fact]
    public void StaffCanAddButCannotEditOrExportCustomers()
    {
        var staff = DefaultRoleTemplates.Staff;
        Assert.Contains(PermissionCodes.CustomersView, staff.Permissions);
        Assert.Contains(PermissionCodes.CustomersAdd, staff.Permissions);
        Assert.Contains(PermissionCodes.ExpensesSubmitOwn, staff.Permissions);
        Assert.DoesNotContain(PermissionCodes.CustomersEdit, staff.Permissions);
        Assert.DoesNotContain(PermissionCodes.CustomersExport, staff.Permissions);
        Assert.DoesNotContain(PermissionCodes.ExpensesApprove, staff.Permissions);
        Assert.DoesNotContain(PermissionCodes.EmployeesViewCompensation, staff.Permissions);
        Assert.DoesNotContain(PermissionCodes.EmployeesEditCompensation, staff.Permissions);
    }

    [Fact]
    public void SchedulingGrantsAreScoped()
    {
        static string[] Grants(DefaultRoleTemplate role) => role.Permissions
            .Where(p => p.StartsWith("services.", StringComparison.Ordinal) ||
                        p.StartsWith("availability.", StringComparison.Ordinal)).Order().ToArray();
        Assert.Equal(new[] { "availability.view_own", "services.view" }, Grants(DefaultRoleTemplates.Staff));
        Assert.Equal(new[] { "availability.manage", "availability.view_branch", "availability.view_own",
            "services.manage_branch", "services.view" }, Grants(DefaultRoleTemplates.Manager));
        Assert.Equal(6, Grants(DefaultRoleTemplates.Ceo).Length);
    }
}
