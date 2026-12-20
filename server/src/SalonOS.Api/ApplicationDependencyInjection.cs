using SalonOS.Application.Authorization.GetMyAccess;
using SalonOS.Application.Authorization.GetPermissionCatalog;
using SalonOS.Application.Authorization.ListMyBranches;
using SalonOS.Application.Employees;
using SalonOS.Application.Employees.ChangeEmployeeBranches;
using SalonOS.Application.Employees.ChangeEmployeeCompensation;
using SalonOS.Application.Employees.CreateEmployee;
using SalonOS.Application.Employees.GetEmployee;
using SalonOS.Application.Employees.Invitations;
using SalonOS.Application.Employees.ListEmployeeCompensation;
using SalonOS.Application.Employees.ListEmployees;
using SalonOS.Application.Employees.TerminateEmployee;
using SalonOS.Application.Employees.UpdateEmployee;
using SalonOS.Application.Features.ListFeatures;
using SalonOS.Application.Features.SetFeatureState;
using SalonOS.Application.PayrollCodes;
using SalonOS.Application.PayrollCodes.AddPayrollRateRevision;
using SalonOS.Application.PayrollCodes.CreatePayrollCode;
using SalonOS.Application.PayrollCodes.ListPayrollCodes;
using SalonOS.Application.PayrollCodes.ReadPayrollRateHistory;
using SalonOS.Application.PayrollCodes.RetirePayrollCode;
using SalonOS.Application.PayrollCodes.UpdatePayrollCode;
using SalonOS.Application.PermissionAudit.ListAuditEvents;
using SalonOS.Application.RoleAssignments.AssignRole;
using SalonOS.Application.RoleAssignments.ListAssignments;
using SalonOS.Application.RoleAssignments.ListRoleAssignmentOptions;
using SalonOS.Application.RoleAssignments.RemoveAssignment;
using SalonOS.Application.Roles.CreateRole;
using SalonOS.Application.Roles.DisableRole;
using SalonOS.Application.Roles.ListRoles;
using SalonOS.Application.Roles.UpdateRole;
using SalonOS.Application.SystemHealth.GetReadiness;

namespace SalonOS.Api;

internal static class ApplicationDependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GetReadinessHandler>();
        services.AddScoped<GetMyAccessHandler>();
        services.AddScoped<ListRoleAssignmentOptionsHandler>();
        services.AddScoped<ListMyBranchesHandler>();
        services.AddScoped<GetPermissionCatalogHandler>();
        services.AddScoped<ListRolesHandler>();
        services.AddScoped<CreateRoleHandler>();
        services.AddScoped<UpdateRoleHandler>();
        services.AddScoped<DisableRoleHandler>();
        services.AddScoped<ListAssignmentsHandler>();
        services.AddScoped<AssignRoleHandler>();
        services.AddScoped<RemoveAssignmentHandler>();
        services.AddScoped<ListFeaturesHandler>();
        services.AddScoped<SetFeatureStateHandler>();
        services.AddScoped<ListAuditEventsHandler>();
        services.AddScoped<PayrollCodeAccess>();
        services.AddScoped<ListPayrollCodesHandler>();
        services.AddScoped<ReadPayrollRateHistoryHandler>();
        services.AddScoped<CreatePayrollCodeHandler>();
        services.AddScoped<UpdatePayrollCodeHandler>();
        services.AddScoped<AddPayrollRateRevisionHandler>();
        services.AddScoped<RetirePayrollCodeHandler>();
        services.AddScoped<EmployeeAccess>();
        services.AddScoped<ListEmployeesHandler>();
        services.AddScoped<GetEmployeeHandler>();
        services.AddScoped<CreateEmployeeHandler>();
        services.AddScoped<UpdateEmployeeHandler>();
        services.AddScoped<ChangeEmployeeBranchesHandler>();
        services.AddScoped<ListEmployeeCompensationHandler>();
        services.AddScoped<ChangeEmployeeCompensationHandler>();
        services.AddScoped<TerminateEmployeeHandler>();
        services.AddScoped<ReadInvitationHandler>();
        services.AddScoped<AcceptInvitationHandler>();
        services.AddScoped<ResendInvitationHandler>();
        return services;
    }
}
