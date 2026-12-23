using System.Collections.Frozen;

namespace SalonOS.Domain.Authorization;

public sealed record DefaultRoleTemplate(
    string Code,
    string DisplayName,
    IReadOnlySet<string> Permissions);

public static class DefaultRoleTemplates
{
    public static readonly DefaultRoleTemplate Ceo = new(
        RoleTemplateCodes.Ceo,
        "CEO",
        PermissionCodes.All);

    public static readonly DefaultRoleTemplate Manager = new(
        RoleTemplateCodes.Manager,
        "Manager",
        new[]
        {
            PermissionCodes.AppointmentsTasksViewBranch,
            PermissionCodes.AppointmentsTasksCreate,
            PermissionCodes.AppointmentsTasksEdit,
            PermissionCodes.AppointmentsTasksCancel,
            PermissionCodes.AppointmentsTasksConfirm,
            PermissionCodes.AppointmentsTasksAssign,
            PermissionCodes.AppointmentsTasksUpdateAssignedTask,
            PermissionCodes.TimekeepingRecordOwn,
            PermissionCodes.TimekeepingViewOwn,
            PermissionCodes.TimekeepingViewBranch,
            PermissionCodes.TimekeepingAdjust,
            PermissionCodes.TimekeepingApprove,
            PermissionCodes.CustomersView,
            PermissionCodes.CustomersAdd,
            PermissionCodes.CustomersEdit,
            PermissionCodes.ExpensesSubmitOwn,
            PermissionCodes.ExpensesViewOwn,
            PermissionCodes.ExpensesViewBranch,
            PermissionCodes.ExpensesApprove,
            PermissionCodes.ServicesManageBranch,
            PermissionCodes.AvailabilityManage,
            PermissionCodes.AvailabilityViewBranch,
            PermissionCodes.EmployeesView,
            PermissionCodes.ServicesView,
            PermissionCodes.AvailabilityViewOwn,
            PermissionCodes.CatalogsView,
            PermissionCodes.NotificationsRead
        }.ToFrozenSet(StringComparer.Ordinal));

    public static readonly DefaultRoleTemplate Staff = new(
        RoleTemplateCodes.Staff,
        "Staff",
        new[]
        {
            PermissionCodes.AppointmentsTasksViewOwn,
            PermissionCodes.AppointmentsTasksCreate,
            PermissionCodes.AppointmentsTasksUpdateAssignedTask,
            PermissionCodes.TimekeepingRecordOwn,
            PermissionCodes.TimekeepingViewOwn,
            PermissionCodes.CustomersView,
            PermissionCodes.CustomersAdd,
            PermissionCodes.ExpensesSubmitOwn,
            PermissionCodes.ExpensesViewOwn,
            PermissionCodes.ServicesView,
            PermissionCodes.AvailabilityViewOwn,
            PermissionCodes.CatalogsView,
            PermissionCodes.NotificationsRead
        }.ToFrozenSet(StringComparer.Ordinal));

    public static readonly IReadOnlyList<DefaultRoleTemplate> All = [Ceo, Manager, Staff];
}
