using SalonOS.Api.Authentication;
using SalonOS.Application.PayrollCodes;
using SalonOS.Application.PayrollCodes.ListPayrollCodes;
using SalonOS.Application.PayrollCodes.ReadPayrollRateHistory;
using SalonOS.Application.PayrollCodes.CreatePayrollCode;
using SalonOS.Application.PayrollCodes.UpdatePayrollCode;
using SalonOS.Application.PayrollCodes.AddPayrollRateRevision;
using SalonOS.Application.PayrollCodes.RetirePayrollCode;
using SalonOS.Application.RoleAssignments.ListRoleAssignmentOptions;
using SalonOS.Application.Authorization.ListMyBranches;
using SalonOS.Api.Configuration;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Errors;
using SalonOS.Application.SystemHealth.GetReadiness;
using SalonOS.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Application.Authorization.GetMyAccess;
using SalonOS.Application.Authorization.GetPermissionCatalog;
using SalonOS.Application.Roles.CreateRole;
using SalonOS.Application.Roles.DisableRole;
using SalonOS.Application.Roles.ListRoles;
using SalonOS.Application.Roles.UpdateRole;
using SalonOS.Application.RoleAssignments.AssignRole;
using SalonOS.Application.RoleAssignments.ListAssignments;
using SalonOS.Application.RoleAssignments.RemoveAssignment;
using SalonOS.Application.Features.ListFeatures;
using SalonOS.Application.Features.SetFeatureState;
using SalonOS.Application.PermissionAudit.ListAuditEvents;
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

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString(ApiConstants.DatabaseConnectionName)
    ?? throw new InvalidOperationException(ApiConstants.DatabaseConnectionRequired);

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var fieldErrors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(error =>
                    string.IsNullOrWhiteSpace(error.ErrorMessage) ? "The value is invalid." : error.ErrorMessage)
                    .ToArray(),
                StringComparer.Ordinal);
        return new BadRequestObjectResult(ApiErrorResponse.From(
            "validation.invalid_request",
            "The request is invalid.",
            context.HttpContext.TraceIdentifier,
            fieldErrors));
    };
});
builder.Services.AddSalonSessions();
builder.Services.AddScoped<GetReadinessHandler>();
builder.Services.AddScoped<GetMyAccessHandler>();
builder.Services.AddScoped<ListRoleAssignmentOptionsHandler>();
builder.Services.AddScoped<ListMyBranchesHandler>();
builder.Services.AddScoped<GetPermissionCatalogHandler>();
builder.Services.AddScoped<ListRolesHandler>();
builder.Services.AddScoped<CreateRoleHandler>();
builder.Services.AddScoped<UpdateRoleHandler>();
builder.Services.AddScoped<DisableRoleHandler>();
builder.Services.AddScoped<ListAssignmentsHandler>();
builder.Services.AddScoped<AssignRoleHandler>();
builder.Services.AddScoped<RemoveAssignmentHandler>();
builder.Services.AddScoped<ListFeaturesHandler>();
builder.Services.AddScoped<SetFeatureStateHandler>();
builder.Services.AddScoped<ListAuditEventsHandler>();
builder.Services.AddScoped<PayrollCodeAccess>();
builder.Services.AddScoped<ListPayrollCodesHandler>();
builder.Services.AddScoped<ReadPayrollRateHistoryHandler>();
builder.Services.AddScoped<CreatePayrollCodeHandler>();
builder.Services.AddScoped<UpdatePayrollCodeHandler>();
builder.Services.AddScoped<AddPayrollRateRevisionHandler>();
builder.Services.AddScoped<RetirePayrollCodeHandler>();
builder.Services.AddScoped<EmployeeAccess>();
builder.Services.AddScoped<ListEmployeesHandler>();
builder.Services.AddScoped<GetEmployeeHandler>();
builder.Services.AddScoped<CreateEmployeeHandler>();
builder.Services.AddScoped<UpdateEmployeeHandler>();
builder.Services.AddScoped<ChangeEmployeeBranchesHandler>();
builder.Services.AddScoped<ListEmployeeCompensationHandler>();
builder.Services.AddScoped<ChangeEmployeeCompensationHandler>();
builder.Services.AddScoped<TerminateEmployeeHandler>();
builder.Services.AddScoped<ReadInvitationHandler>();
builder.Services.AddScoped<AcceptInvitationHandler>();
builder.Services.AddScoped<ResendInvitationHandler>();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();
app.UseExceptionHandler();
app.UseSalonSessions();
app.MapControllers();
app.Run();

public partial class Program;
