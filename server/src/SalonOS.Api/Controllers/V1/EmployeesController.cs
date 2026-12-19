using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Contracts.Employees;
using SalonOS.Api.Errors;
using SalonOS.Application.Abstractions.Employees;
using SalonOS.Application.Common;
using SalonOS.Application.Employees.ChangeEmployeeBranches;
using SalonOS.Application.Employees.ChangeEmployeeCompensation;
using SalonOS.Application.Employees.CreateEmployee;
using SalonOS.Application.Employees.GetEmployee;
using SalonOS.Application.Employees.Invitations;
using SalonOS.Application.Employees.ListEmployeeCompensation;
using SalonOS.Application.Employees.ListEmployees;
using SalonOS.Application.Employees.TerminateEmployee;
using SalonOS.Application.Employees.UpdateEmployee;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/employees")]
public sealed class EmployeesController(ListEmployeesHandler list, GetEmployeeHandler get,
    CreateEmployeeHandler create, UpdateEmployeeHandler update, ChangeEmployeeBranchesHandler changeBranches,
    ListEmployeeCompensationHandler compensation, ChangeEmployeeCompensationHandler changeCompensation,
    TerminateEmployeeHandler terminate, ResendInvitationHandler resend, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EmployeeResponse>>>> List(Guid organizationId,
        [FromQuery] Guid? branchId, [FromQuery] DateOnly? effectiveOn, [FromQuery] string? search,
        [FromQuery] bool? active, CancellationToken ct)
    {
        var date = effectiveOn ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var result = await list.HandleAsync(AccountId(), organizationId, branchId, date, search, active, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<EmployeeResponse>>(items =>
            items.Select(EmployeeResponse.From).ToArray()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<EmployeeResponse>>> Get(Guid organizationId, Guid id,
        CancellationToken ct) => this.ToActionResult((await get.HandleAsync(
            AccountId(), organizationId, id, ct)).Map(EmployeeResponse.From));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<CreateEmployeeResponse>>> Create(Guid organizationId,
        CreateEmployeeRequest request, CancellationToken ct)
    {
        if (request.Compensation is null)
            return Invalid<CreateEmployeeResponse>("compensation", "employees.compensation_required");
        var command = new CreateEmployeeCommand(request.Email ?? string.Empty, request.FullName ?? string.Empty,
            request.Phone ?? string.Empty, request.StartDate,
            request.Branches?.Select(x => new NewEmployeeBranch(x.BranchId, x.EffectiveFrom)).ToArray() ?? [],
            new EmployeeCompensationInput(request.Compensation.PayrollCodeId, request.Compensation.RevisionId,
                request.Compensation.EffectiveFrom, request.Compensation.TravelAllowance));
        var result = await create.HandleAsync(AccountId(), organizationId, command, ct);
        return this.ToActionResult(result.Map(x => new CreateEmployeeResponse(
            EmployeeResponse.From(x.Employee), x.InvitationToken)));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<EmployeeResponse>>> Update(Guid organizationId, Guid id,
        UpdateEmployeeRequest request, CancellationToken ct) => this.ToActionResult((await update.HandleAsync(
            AccountId(), organizationId, id, new(request.FullName ?? string.Empty,
                request.Phone ?? string.Empty, request.ExpectedVersion), ct)).Map(EmployeeResponse.From));

    [HttpPost("{id:guid}/branches")]
    public async Task<ActionResult<ApiResponse<EmployeeResponse>>> ChangeBranches(Guid organizationId, Guid id,
        ChangeEmployeeBranchesRequest request, CancellationToken ct) => this.ToActionResult(
            (await changeBranches.HandleAsync(AccountId(), organizationId, id,
                new(request.EffectiveFrom, request.BranchIds ?? [], request.ExpectedVersion), ct))
            .Map(EmployeeResponse.From));

    [HttpGet("{id:guid}/compensation")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EmployeeCompensationResponse>>>> Compensation(
        Guid organizationId, Guid id, CancellationToken ct)
    {
        var result = await compensation.HandleAsync(AccountId(), organizationId, id, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<EmployeeCompensationResponse>>(items =>
            items.Select(EmployeeCompensationResponse.From).ToArray()));
    }

    [HttpPost("{id:guid}/compensation")]
    public async Task<ActionResult<ApiResponse<EmployeeCompensationResponse>>> ChangeCompensation(
        Guid organizationId, Guid id, ChangeEmployeeCompensationRequest request, CancellationToken ct) =>
        this.ToActionResult((await changeCompensation.HandleAsync(AccountId(), organizationId, id,
            new(request.PayrollCodeId, request.RevisionId, request.EffectiveFrom,
                request.TravelAllowance, request.ExpectedVersion), ct)).Map(EmployeeCompensationResponse.From));

    [HttpPost("{id:guid}/terminate")]
    public async Task<ActionResult<ApiResponse<EmployeeResponse>>> Terminate(Guid organizationId, Guid id,
        TerminateEmployeeRequest request, CancellationToken ct) => this.ToActionResult((await terminate.HandleAsync(
            AccountId(), organizationId, id, new(request.TerminationDate, request.ExpectedVersion), ct))
            .Map(EmployeeResponse.From));

    [HttpPost("{id:guid}/invitation/resend")]
    public async Task<ActionResult<ApiResponse<InvitationTokenResponse>>> Resend(Guid organizationId, Guid id,
        CancellationToken ct) => this.ToActionResult((await resend.HandleAsync(
            AccountId(), organizationId, id, ct)).Map(x => new InvitationTokenResponse(x)));

    private ActionResult<ApiResponse<T>> Invalid<T>(string field, string code) => this.ToActionResult(
        OperationResult<T>.Failure(new("employees.invalid", "Check the employee fields.", ErrorKind.Validation,
            new Dictionary<string, string[]> { [field] = [code] })));
    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
