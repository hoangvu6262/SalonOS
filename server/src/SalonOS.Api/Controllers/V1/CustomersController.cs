using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using SalonOS.Api.Contracts.Common;
using SalonOS.Api.Contracts.Customers;
using SalonOS.Api.Errors;
using SalonOS.Application.Customers.ListCustomers;
using SalonOS.Application.Customers.GetCustomer;
using SalonOS.Application.Customers.MatchCustomer;
using SalonOS.Application.Customers.ListResponsibleEmployees;
using SalonOS.Application.Customers.CreateCustomer;

namespace SalonOS.Api.Controllers.V1;

[ApiController]
[Route("api/v1/organizations/{organizationId:guid}/customers")]
public sealed class CustomersController(
    ListCustomersHandler list,
    GetCustomerHandler get,
    MatchCustomerHandler match,
    ListResponsibleEmployeesHandler employees,
    CreateCustomerHandler create) : ControllerBase
{
    private Guid AccountId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<CustomerResponseDto>>>> List(
        Guid organizationId, [FromQuery] Guid branchId, string? search, CancellationToken ct)
    {
        var result = await list.HandleAsync(AccountId(), organizationId, branchId, search, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<CustomerResponseDto>>(rows => rows.Select(CustomerResponseDto.From).ToArray()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponseDto<CustomerResponseDto>>> Get(
        Guid organizationId, [FromQuery] Guid branchId, Guid id, CancellationToken ct)
    {
        var result = await get.HandleAsync(AccountId(), organizationId, branchId, id, ct);
        return this.ToActionResult(result.Map(CustomerResponseDto.From));
    }

    [HttpPost("match")]
    public async Task<ActionResult<ApiResponseDto<CustomerMatchDto>>> Match(
        Guid organizationId, [FromQuery] Guid branchId, ContactRequestDto input, CancellationToken ct)
    {
        var result = await match.HandleAsync(AccountId(), organizationId, branchId, new(input.Phone, input.Email), ct);
        return this.ToActionResult(result.Map(CustomerMatchDto.From));
    }

    [HttpGet("responsible-employees")]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<ResponsibleEmployeeDto>>>> Employees(
        Guid organizationId, [FromQuery] Guid branchId, CancellationToken ct)
    {
        var result = await employees.HandleAsync(AccountId(), organizationId, branchId, ct);
        return this.ToActionResult(result.Map<IReadOnlyList<ResponsibleEmployeeDto>>(rows => rows.Select(ResponsibleEmployeeDto.From).ToArray()));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<CreatedCustomerDto>>> Create(
        Guid organizationId, [FromQuery] Guid branchId, CreateCustomerRequestDto input, CancellationToken ct)
    {
        var result = await create.HandleAsync(AccountId(), organizationId, branchId, input.ToInput(), ct);
        return this.ToActionResult(result.Map(id => new CreatedCustomerDto(id)));
    }
}
