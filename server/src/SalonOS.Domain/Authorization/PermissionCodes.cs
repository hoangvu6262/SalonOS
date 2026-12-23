using System.Collections.Frozen;

namespace SalonOS.Domain.Authorization;

public static class PermissionCodes
{
    public const string AppointmentsTasksViewOwn = "appointments_tasks.view_own";
    public const string AppointmentsTasksViewBranch = "appointments_tasks.view_branch";
    public const string AppointmentsTasksViewOrganization = "appointments_tasks.view_organization";
    public const string AppointmentsTasksCreate = "appointments_tasks.create";
    public const string AppointmentsTasksEdit = "appointments_tasks.edit";
    public const string AppointmentsTasksCancel = "appointments_tasks.cancel";
    public const string AppointmentsTasksConfirm = "appointments_tasks.confirm";
    public const string AppointmentsTasksAssign = "appointments_tasks.assign";
    public const string AppointmentsTasksUpdateAssignedTask = "appointments_tasks.update_assigned_task";

    public const string TimekeepingRecordOwn = "timekeeping.record_own";
    public const string TimekeepingViewOwn = "timekeeping.view_own";
    public const string TimekeepingViewBranch = "timekeeping.view_branch";
    public const string TimekeepingViewOrganization = "timekeeping.view_organization";
    public const string TimekeepingAdjust = "timekeeping.adjust";
    public const string TimekeepingApprove = "timekeeping.approve";

    public const string PayrollViewOwn = "payroll.view_own";
    public const string PayrollViewBranch = "payroll.view_branch";
    public const string PayrollViewOrganization = "payroll.view_organization";
    public const string PayrollCalculate = "payroll.calculate";
    public const string PayrollApprove = "payroll.approve";
    public const string PayrollExport = "payroll.export";
    public const string PayrollManageCodes = "payroll.manage_codes";

    public const string CustomersView = "customers.view";
    public const string CustomersAdd = "customers.add";
    public const string CustomersEdit = "customers.edit";
    public const string CustomersExport = "customers.export";

    public const string ExpensesSubmitOwn = "expenses.submit_own";
    public const string ExpensesViewOwn = "expenses.view_own";
    public const string ExpensesViewBranch = "expenses.view_branch";
    public const string ExpensesViewOrganization = "expenses.view_organization";
    public const string ExpensesApprove = "expenses.approve";
    public const string ExpensesViewReports = "expenses.view_reports";

    public const string EmployeesView = "employees.view";
    public const string EmployeesAdd = "employees.add";
    public const string EmployeesEdit = "employees.edit";
    public const string EmployeesViewCompensation = "employees.view_compensation";
    public const string EmployeesEditCompensation = "employees.edit_compensation";

    public const string CatalogsView = "catalogs.view";
    public const string CatalogsManage = "catalogs.manage";
    public const string StatisticsView = "statistics.view";
    public const string StatisticsExport = "statistics.export";
    public const string GmailConfigureConnections = "gmail.configure_connections";
    public const string GmailViewBookings = "gmail.view_bookings";
    public const string GmailManageRouting = "gmail.manage_routing";
    public const string NotificationsRead = "notifications.read";
    public const string NotificationsConfigure = "notifications.configure";

    public const string AdministrationManageAccess = "administration.manage_access";
    public const string AdministrationManageMembers = "administration.manage_members";
    public const string AdministrationManageBranches = "administration.manage_branches";
    public const string AdministrationManageFeatures = "administration.manage_features";
    public const string AdministrationViewAudit = "administration.view_audit";

    public const string ServicesView = "services.view";
    public const string ServicesManage = "services.manage";
    public const string ServicesManageBranch = "services.manage_branch";
    public const string AvailabilityViewOwn = "availability.view_own";
    public const string AvailabilityViewBranch = "availability.view_branch";
    public const string AvailabilityManage = "availability.manage";

    public static readonly FrozenSet<string> All = new[]
    {
        AppointmentsTasksViewOwn, AppointmentsTasksViewBranch, AppointmentsTasksViewOrganization,
        AppointmentsTasksCreate, AppointmentsTasksEdit, AppointmentsTasksCancel,
        AppointmentsTasksConfirm, AppointmentsTasksAssign, AppointmentsTasksUpdateAssignedTask,
        TimekeepingRecordOwn, TimekeepingViewOwn, TimekeepingViewBranch,
        TimekeepingViewOrganization, TimekeepingAdjust, TimekeepingApprove,
        PayrollViewOwn, PayrollViewBranch, PayrollViewOrganization, PayrollCalculate,
        PayrollApprove, PayrollExport, PayrollManageCodes,
        CustomersView, CustomersAdd, CustomersEdit, CustomersExport,
        ExpensesSubmitOwn, ExpensesViewOwn, ExpensesViewBranch, ExpensesViewOrganization,
        ExpensesApprove, ExpensesViewReports,
        EmployeesView, EmployeesAdd, EmployeesEdit,
        EmployeesViewCompensation, EmployeesEditCompensation,
        ServicesView, ServicesManage, ServicesManageBranch, AvailabilityViewOwn, AvailabilityViewBranch, AvailabilityManage,
        CatalogsView, CatalogsManage, StatisticsView, StatisticsExport,
        GmailConfigureConnections, GmailManageRouting, GmailViewBookings,
        NotificationsRead, NotificationsConfigure,
        AdministrationManageAccess, AdministrationManageMembers, AdministrationManageBranches,
        AdministrationManageFeatures, AdministrationViewAudit
    }.ToFrozenSet(StringComparer.Ordinal);
}
