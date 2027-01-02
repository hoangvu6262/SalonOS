using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Appointments;
using SalonOS.Application.Appointments.AssignAppointment;
using SalonOS.Application.Appointments.CancelAppointment;
using SalonOS.Application.Appointments.ConfirmAppointment;
using SalonOS.Application.Appointments.CreateAppointment;
using SalonOS.Application.Appointments.GetAppointment;
using SalonOS.Application.Authorization;
using SalonOS.Application.Availability.CheckVisit;
using SalonOS.Application.Common;
using SalonOS.Domain.Appointments;
using SalonOS.Domain.Authorization;
using SalonOS.Domain.Availability;
using SalonOS.Domain.Customers;
using SalonOS.Domain.Services;
using Xunit;

namespace SalonOS.Application.Tests.Appointments;

public sealed class AppointmentHandlersTests
{
    private static readonly TimeZoneInfo Tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
    private static readonly Guid AccountId = Guid.NewGuid();
    private static readonly Guid MemberId = Guid.NewGuid();
    private static readonly Guid OrgId = Guid.NewGuid();
    private static readonly Guid BranchId = Guid.NewGuid();
    private static readonly Guid EmployeeId = Guid.NewGuid();
    private static readonly Guid ServiceId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();

    private static readonly HashSet<string> AllFeatures =
    [
        FeatureCodes.AppointmentsTasks,
        FeatureCodes.Customers,
        FeatureCodes.Services,
        FeatureCodes.Availability,
        FeatureCodes.Employees
    ];

    private static AppointmentScheduler BuildScheduler(IAppointmentStore store) =>
        new(
            store,
            new VisitQuery(new StaticVisitReader(new VisitData(
                Tokyo,
                [new OfferingTime(60, null, 0)],
                0,
                0,
                [new VisitStaff(EmployeeId, [ServiceId], [new WorkingPeriod(9 * 60, 18 * 60)], null)]))),
            TimeProvider.System,
            new AppointmentOptions());

    [Fact]
    public async Task CreateWithConfirmRequiresConfirmPermission()
    {
        var evaluator = new StubEvaluator(AllFeatures, [PermissionCodes.AppointmentsTasksCreate, PermissionCodes.CustomersView]);
        var handler = new CreateAppointmentHandler(
            new AppointmentAccess(evaluator),
            new StubCustomerStore(CustomerId),
            BuildScheduler(new StubStore(Tokyo)), null!);

        var denied = await handler.HandleAsync(
            AccountId,
            new CreateAppointmentInput(
                OrgId, BranchId, Guid.NewGuid(), CustomerId, null, EmployeeId,
                new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], Confirm: true, null),
            CancellationToken.None);

        Assert.False(denied.IsSuccess);
        Assert.Equal(AuthorizationErrors.PermissionDenied.Code, denied.Error!.Code);
    }

    [Fact]
    public async Task AssignWithConfirmRequiresConfirmPermission()
    {
        var evaluator = new StubEvaluator(AllFeatures, [PermissionCodes.AppointmentsTasksAssign]);
        var handler = new AssignAppointmentHandler(new AppointmentAccess(evaluator), BuildScheduler(new StubStore(Tokyo)));

        var denied = await handler.HandleAsync(
            AccountId,
            new AssignAppointmentInput(OrgId, BranchId, Guid.NewGuid(), 1, EmployeeId, Confirm: true),
            CancellationToken.None);

        Assert.False(denied.IsSuccess);
        Assert.Equal(AuthorizationErrors.PermissionDenied.Code, denied.Error!.Code);
    }

    [Fact]
    public async Task DisabledDependencyFeatureBlocksOperations()
    {
        var missingServices = new HashSet<string>(AllFeatures);
        missingServices.Remove(FeatureCodes.Services);
        var evaluator = new StubEvaluator(missingServices, [PermissionCodes.AppointmentsTasksConfirm]);
        var handler = new ConfirmAppointmentHandler(new AppointmentAccess(evaluator), BuildScheduler(new StubStore(Tokyo)));

        var blocked = await handler.HandleAsync(
            AccountId,
            new ConfirmAppointmentInput(OrgId, BranchId, Guid.NewGuid(), 1),
            CancellationToken.None);

        Assert.False(blocked.IsSuccess);
        Assert.Equal(AuthorizationErrors.FeatureDisabled.Code, blocked.Error!.Code);
    }

    [Fact]
    public async Task GetAppointmentEnforcesOwnScope()
    {
        var store = new StubStore(Tokyo);
        var evaluator = new StubEvaluator(AllFeatures, [PermissionCodes.AppointmentsTasksViewOwn]);
        var handler = new GetAppointmentHandler(new AppointmentAccess(evaluator), store);

        var result = await handler.HandleAsync(AccountId, OrgId, BranchId, Guid.NewGuid(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AppointmentErrors.NotFound.Code, result.Error!.Code);
        Assert.Equal(MemberId, store.LastOwnMemberId);
    }

    [Fact]
    public async Task InlineCustomerConflictReturnsCustomerConflictWithoutCreating()
    {
        var evaluator = new StubEvaluator(
            AllFeatures,
            [PermissionCodes.AppointmentsTasksCreate, PermissionCodes.CustomersView, PermissionCodes.CustomersAdd]);
        var customerStore = new StubCustomerStore(CustomerId) { MatchOutcome = CustomerContact.Conflict };
        var handler = new CreateAppointmentHandler(
            new AppointmentAccess(evaluator),
            customerStore,
            BuildScheduler(new StubStore(Tokyo)), null!);

        var result = await handler.HandleAsync(
            AccountId,
            new CreateAppointmentInput(
                OrgId, BranchId, Guid.NewGuid(), null,
                new InlineCustomerInput("Aiko", "09012345678", "aiko@example.com"),
                EmployeeId, new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], false, null),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(AppointmentErrors.CustomerConflict.Code, result.Error!.Code);
        Assert.Equal(0, customerStore.CreateCount);
    }

    [Fact]
    public async Task CancelRejectsOversizedReasonBeforeCallingStore()
    {
        var evaluator = new StubEvaluator(AllFeatures, [PermissionCodes.AppointmentsTasksCancel]);
        var handler = new CancelAppointmentHandler(new AppointmentAccess(evaluator), BuildScheduler(new StubStore(Tokyo)));

        var result = await handler.HandleAsync(
            AccountId,
            new CancelAppointmentInput(OrgId, BranchId, Guid.NewGuid(), 1, new string('x', 501)),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorKind.Validation, result.Error!.Kind);
    }

    private sealed class StubEvaluator(IReadOnlySet<string> features, IEnumerable<string> permissions) : IAccessEvaluator
    {
        private readonly HashSet<string> _permissions = [.. permissions];

        public Task<OperationResult<AccessSnapshot>> EvaluateAsync(AccessRequest request, CancellationToken ct)
        {
            if (!_permissions.Contains(request.PermissionCode))
                return Task.FromResult(OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.PermissionDenied));
            return Task.FromResult(OperationResult<AccessSnapshot>.Success(new AccessSnapshot(
                request.AccountId, request.OrganizationId, MemberId, request.BranchId, features, _permissions, [])));
        }
    }

    private sealed class StaticVisitReader(VisitData data) : IVisitReader
    {
        public Task<VisitData?> LoadAsync(VisitInput input, CancellationToken ct) => Task.FromResult<VisitData?>(data);
    }

    private sealed class StubCustomerStore(Guid existingId) : ICustomerStore
    {
        public string MatchOutcome { get; init; } = CustomerContact.Existing;
        public int CreateCount { get; private set; }

        public Task<IReadOnlyList<CustomerView>> ListAsync(CustomerScope scope, string search, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CustomerView>>([]);

        public Task<CustomerView?> GetAsync(CustomerScope scope, Guid id, CancellationToken ct) =>
            Task.FromResult<CustomerView?>(id == existingId
                ? new CustomerView(id, "1", "Aiko", "09012345678", null, null, [])
                : null);

        public Task<CustomerMatch> MatchAsync(CustomerScope scope, CustomerContact contact, CancellationToken ct) =>
            Task.FromResult(new CustomerMatch(MatchOutcome, MatchOutcome == CustomerContact.Existing
                ? [new CustomerView(existingId, "1", "Aiko", "09012345678", null, null, [])]
                : []));

        public Task<IReadOnlyList<EmployeeOption>> EmployeesAsync(CustomerScope scope, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<EmployeeOption>>([]);

        public Task<OperationResult<Guid>> CreateAsync(CustomerScope scope, NewCustomer input, CancellationToken ct)
        {
            CreateCount++;
            return Task.FromResult(OperationResult<Guid>.Success(Guid.NewGuid()));
        }
    }

    private sealed class StubStore(TimeZoneInfo zone) : IAppointmentStore
    {
        public Guid? LastOwnMemberId { get; private set; }

        public Task<TimeZoneInfo?> GetBranchTimeZoneAsync(Guid organizationId, Guid branchId, CancellationToken ct) =>
            Task.FromResult<TimeZoneInfo?>(zone);

        public Task<IReadOnlyList<AppointmentClusterItem>> LoadOverlapClusterReadOnlyAsync(
            Guid organizationId, Guid branchId, DateTimeOffset startUtc, DateTimeOffset cleanupEndUtc, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AppointmentClusterItem>>([]);

        public Task<IReadOnlyList<AppointmentEmployeeOption>> GetEmployeeOptionsAsync(
            Guid organizationId, Guid[] employeeIds, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AppointmentEmployeeOption>>([]);

        public Task<AppointmentView?> GetByIdAsync(Guid organizationId, Guid branchId, Guid appointmentId, Guid? ownMemberId, CancellationToken ct)
        {
            LastOwnMemberId = ownMemberId;
            return Task.FromResult<AppointmentView?>(null);
        }

        public Task<PagedAppointmentsResult> ListAsync(
            Guid organizationId, Guid branchId, AppointmentListFilter filter, Guid? ownMemberId, int page, int pageSize, TimeZoneInfo branchTimeZone, CancellationToken ct) =>
            Task.FromResult(new PagedAppointmentsResult([], page, pageSize, 0, branchTimeZone.Id));

        public Task<CalendarAppointmentsResult> ListCalendarAsync(
            Guid organizationId, Guid branchId, AppointmentListFilter filter, Guid? ownMemberId, TimeZoneInfo branchTimeZone, CancellationToken ct) =>
            Task.FromResult(new CalendarAppointmentsResult([], branchTimeZone.Id));

        public Task<IReadOnlyList<AppointmentSummary>> ListUnassignedAsync(
            Guid organizationId, Guid branchId, DateTimeOffset? windowStartUtc, DateTimeOffset? windowEndUtc, TimeZoneInfo branchTimeZone, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AppointmentSummary>>([]);

        public Task<OperationResult<T>> ExecuteBranchLockedAsync<T>(
            Guid organizationId, Guid branchId, Func<IAppointmentTransaction, Task<OperationResult<T>>> work, CancellationToken ct) =>
            Task.FromResult(OperationResult<T>.Failure(AppointmentErrors.NotFound));
    }
}
