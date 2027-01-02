using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Application.Customers;
using SalonOS.Domain.Authorization;
using SalonOS.Domain.Customers;

namespace SalonOS.Application.Appointments.CreateAppointment;

public sealed class CreateAppointmentHandler(
    AppointmentAccess access,
    ICustomerStore customers,
    AppointmentScheduler scheduler,
    ICustomerSourceStore sources)
{
    public async Task<OperationResult<AppointmentView>> HandleAsync(
        Guid accountId,
        CreateAppointmentInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckAsync(
            accountId,
            input.OrganizationId,
            input.BranchId,
            PermissionCodes.AppointmentsTasksCreate,
            ct);
        if (!grant.IsSuccess)
            return OperationResult<AppointmentView>.Failure(grant.Error!);

        var snapshot = grant.Value!;
        if (input.Confirm && !snapshot.Permissions.Contains(PermissionCodes.AppointmentsTasksConfirm))
            return OperationResult<AppointmentView>.Failure(AuthorizationErrors.PermissionDenied);

        if (input.BookingSourceId is Guid sourceId)
        {
            if (!snapshot.EnabledFeatures.Contains(FeatureCodes.Catalogs))
                return OperationResult<AppointmentView>.Failure(AuthorizationErrors.FeatureDisabled);
            if (!snapshot.Permissions.Contains(PermissionCodes.CatalogsView))
                return OperationResult<AppointmentView>.Failure(AuthorizationErrors.PermissionDenied);
            var source = await sources.GetAsync(input.OrganizationId, sourceId, ct);
            if (!source.IsSuccess || !source.Value!.IsActive)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.SourceUnavailable);
        }

        var customerIdResult = await ResolveCustomerAsync(snapshot, input, ct);
        if (!customerIdResult.IsSuccess)
            return OperationResult<AppointmentView>.Failure(customerIdResult.Error!);

        return await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                input.OrganizationId,
                input.BranchId,
                snapshot.MemberId,
                input.RequestId,
                customerIdResult.Value,
                input.EmployeeId,
                input.LocalStart,
                input.LocalEnd,
                input.ServiceIds,
                input.Confirm,
                input.Notes,
                input.BookingSourceId),
            ct);
    }

    private async Task<OperationResult<Guid>> ResolveCustomerAsync(
        AccessSnapshot snapshot,
        CreateAppointmentInput input,
        CancellationToken ct)
    {
        if (input.CustomerId is not null && input.Customer is not null)
            return OperationResult<Guid>.Failure(AppointmentErrors.Validation("customer", "Supply either customerId or customer, not both."));
        if (input.CustomerId is null && input.Customer is null)
            return OperationResult<Guid>.Failure(AppointmentErrors.Validation("customer", "A customer reference or contact is required."));

        var scope = new CustomerScope(
            input.OrganizationId,
            input.BranchId,
            snapshot.EnabledFeatures.Contains(FeatureCodes.Catalogs) && snapshot.Permissions.Contains(PermissionCodes.CatalogsView),
            snapshot.EnabledFeatures.Contains(FeatureCodes.Employees));

        if (!snapshot.Permissions.Contains(PermissionCodes.CustomersView))
            return OperationResult<Guid>.Failure(AuthorizationErrors.PermissionDenied);

        if (input.CustomerId is { } existingId)
        {
            if (existingId == Guid.Empty)
                return OperationResult<Guid>.Failure(AuthorizationErrors.ResourceNotFound);

            var found = await customers.GetAsync(scope, existingId, ct);
            return found is null
                ? OperationResult<Guid>.Failure(AuthorizationErrors.ResourceNotFound)
                : OperationResult<Guid>.Success(found.Id);
        }

        var inline = input.Customer!;
        var contact = new CustomerContact(inline.Phone, inline.Email);
        var errors = contact.Validate();
        var fullName = inline.FullName?.Trim() ?? string.Empty;
        if (fullName.Length == 0)
            errors["fullName"] = ["customers.name_required"];
        if (errors.Count > 0)
            return OperationResult<Guid>.Failure(CustomerErrors.Validation(errors));

        var match = await customers.MatchAsync(scope, contact, ct);
        if (match.Outcome == CustomerContact.Existing)
            return OperationResult<Guid>.Success(match.Matches[0].Id);
        if (match.Outcome == CustomerContact.Conflict)
            return OperationResult<Guid>.Failure(AppointmentErrors.CustomerConflict);

        if (!snapshot.Permissions.Contains(PermissionCodes.CustomersAdd))
            return OperationResult<Guid>.Failure(AuthorizationErrors.PermissionDenied);

        var created = await customers.CreateAsync(scope, new NewCustomer(fullName, contact, null, []), ct);
        if (!created.IsSuccess)
        {
            if (created.Error?.Kind == ErrorKind.Conflict)
                return OperationResult<Guid>.Failure(AppointmentErrors.CustomerConflict);
            return OperationResult<Guid>.Failure(created.Error!);
        }

        return OperationResult<Guid>.Success(created.Value);
    }
}
