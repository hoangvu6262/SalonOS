using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Appointments;
using SalonOS.Application.Appointments.CalendarAppointments;
using SalonOS.Application.Appointments.ListAppointments;
using SalonOS.Application.Appointments.ListUnassignedAppointments;
using SalonOS.Application.Authorization;
using SalonOS.Application.Availability.CheckVisit;
using SalonOS.Application.Common;
using SalonOS.Domain.Appointments;
using SalonOS.Domain.Authorization;
using SalonOS.Domain.Availability;
using SalonOS.Domain.Services;
using Xunit;

namespace SalonOS.Application.Tests.Appointments;

public sealed class AppointmentQueriesTests
{
    private static readonly TimeZoneInfo Tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
    private static readonly Guid AccountId = Guid.NewGuid();
    private static readonly Guid MemberId = Guid.NewGuid();
    private static readonly Guid OrgId = Guid.NewGuid();
    private static readonly Guid BranchId = Guid.NewGuid();
    private static readonly Guid ServiceId = Guid.NewGuid();
    private static readonly Guid OtherServiceId = Guid.NewGuid();

    private static readonly HashSet<string> AllFeatures =
    [
        FeatureCodes.AppointmentsTasks,
        FeatureCodes.Customers,
        FeatureCodes.Services,
        FeatureCodes.Availability,
        FeatureCodes.Employees
    ];

    [Fact]
    public async Task ListAppointmentsEnforcesOwnScopeAndIgnoresForgedEmployeeFilter()
    {
        var store = new SpyAppointmentStore(Tokyo);
        var access = new AppointmentAccess(new StubEvaluator(AllFeatures, [PermissionCodes.AppointmentsTasksViewOwn]));
        var handler = new ListAppointmentsHandler(access, store);

        var result = await handler.HandleAsync(
            AccountId,
            new ListAppointmentsInput(
                OrgId, BranchId,
                new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 30),
                EmployeeId: Guid.NewGuid(),
                Statuses: null,
                UnassignedOnly: true,
                IncludeCancelled: false,
                Page: 1,
                PageSize: 20),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(MemberId, store.LastOwnMemberId);
        Assert.Null(store.LastFilter!.EmployeeId);
        Assert.False(store.LastFilter.UnassignedOnly);
    }

    [Fact]
    public async Task ListAndCalendarRejectInvalidDateRangesAndOversizedWindows()
    {
        var store = new SpyAppointmentStore(Tokyo);
        var access = new AppointmentAccess(new StubEvaluator(AllFeatures, [PermissionCodes.AppointmentsTasksViewBranch]));
        var listHandler = new ListAppointmentsHandler(access, store);
        var calHandler = new CalendarAppointmentsHandler(access, store);

        var reversed = await listHandler.HandleAsync(
            AccountId,
            new ListAppointmentsInput(OrgId, BranchId, new DateOnly(2026, 12, 30), new DateOnly(2026, 12, 29), null, null, false, false, 1, 20),
            CancellationToken.None);
        Assert.False(reversed.IsSuccess);
        Assert.Equal(AppointmentErrors.InvalidDateRange.Code, reversed.Error!.Code);

        var tooLargePage = await listHandler.HandleAsync(
            AccountId,
            new ListAppointmentsInput(OrgId, BranchId, new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 30), null, null, false, false, 1, 101),
            CancellationToken.None);
        Assert.False(tooLargePage.IsSuccess);
        Assert.Equal("validation.invalid_request", tooLargePage.Error!.Code);

        var tooWideCalendar = await calHandler.HandleAsync(
            AccountId,
            new CalendarAppointmentsInput(OrgId, BranchId, new DateOnly(2026, 1, 1), new DateOnly(2026, 4, 1), null, null, false, false),
            CancellationToken.None);
        Assert.False(tooWideCalendar.IsSuccess);
        Assert.Equal(AppointmentErrors.DateRangeTooLarge.Code, tooWideCalendar.Error!.Code);
    }

    [Fact]
    public async Task ListUnassignedDeniesViewOwnOnlyAndAllowsViewBranch()
    {
        var store = new SpyAppointmentStore(Tokyo);

        var ownHandler = new ListUnassignedAppointmentsHandler(
            new AppointmentAccess(new StubEvaluator(AllFeatures, [PermissionCodes.AppointmentsTasksViewOwn])),
            store);
        var denied = await ownHandler.HandleAsync(
            AccountId,
            new ListUnassignedAppointmentsInput(OrgId, BranchId, null, null),
            CancellationToken.None);
        Assert.False(denied.IsSuccess);
        Assert.Equal(AuthorizationErrors.PermissionDenied.Code, denied.Error!.Code);

        var branchHandler = new ListUnassignedAppointmentsHandler(
            new AppointmentAccess(new StubEvaluator(AllFeatures, [PermissionCodes.AppointmentsTasksViewBranch])),
            store);
        var allowed = await branchHandler.HandleAsync(
            AccountId,
            new ListUnassignedAppointmentsInput(OrgId, BranchId, new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 30)),
            CancellationToken.None);
        Assert.True(allowed.IsSuccess);
    }

    [Fact]
    public async Task CheckAsyncClassifiesUnavailableEmployeesByBlockingReason()
    {
        var empAvailable = Guid.NewGuid();
        var empNotQualified = Guid.NewGuid();
        var empOffShift = Guid.NewGuid();
        var empBooked = Guid.NewGuid();
        var empHoldBlocked = Guid.NewGuid();

        var startLocal = new DateTime(2026, 12, 29, 10, 0, 0);
        var startUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(startLocal, DateTimeKind.Unspecified), Tokyo));
        var endUtc = startUtc.AddMinutes(60);

        // Two qualified working staff (empBooked + empHoldBlocked) where empBooked has a named booking
        // and there is 1 unassigned hold that needs empHoldBlocked (or empAvailable).
        // Let's test hold_conflict cleanly in a separate check below, and test not_qualified + outside_working_hours + slot_conflict here.
        var store = new SpyAppointmentStore(Tokyo)
        {
            ClusterItems =
            [
                new AppointmentClusterItem(Guid.NewGuid(), empBooked, startUtc, endUtc, 60, [ServiceId])
            ],
            EmployeeOptions =
            [
                new AppointmentEmployeeOption(empAvailable, "E1", "Aiko"),
                new AppointmentEmployeeOption(empNotQualified, "E2", "Binh"),
                new AppointmentEmployeeOption(empOffShift, "E3", "Chi"),
                new AppointmentEmployeeOption(empBooked, "E4", "Dao")
            ]
        };

        var visitData = new VisitData(
            Tokyo,
            [new OfferingTime(60, null, 0)],
            0,
            0,
            [
                new VisitStaff(empAvailable, [ServiceId], [new WorkingPeriod(9 * 60, 18 * 60)], null),
                new VisitStaff(empNotQualified, [OtherServiceId], [new WorkingPeriod(9 * 60, 18 * 60)], null),
                new VisitStaff(empOffShift, [ServiceId], [new WorkingPeriod(13 * 60, 18 * 60)], null),
                new VisitStaff(empBooked, [ServiceId], [new WorkingPeriod(9 * 60, 18 * 60)], null)
            ]);

        var scheduler = new AppointmentScheduler(store, new VisitQuery(new StaticVisitReader(visitData)), TimeProvider.System, new AppointmentOptions());
        var check = await scheduler.CheckAsync(
            new CheckAppointmentInput(OrgId, BranchId, startLocal, null, [ServiceId], null),
            CancellationToken.None);

        Assert.True(check.IsSuccess);
        Assert.Single(check.Value!.EligibleEmployees);
        Assert.Equal(empAvailable, check.Value.EligibleEmployees[0].Id);

        var unavailable = check.Value.UnavailableEmployees!.ToDictionary(u => u.Id, u => u.Reason);
        Assert.Equal(UnavailableEmployeeReason.NotQualified, unavailable[empNotQualified]);
        Assert.Equal(UnavailableEmployeeReason.OutsideWorkingHours, unavailable[empOffShift]);
        Assert.Equal(UnavailableEmployeeReason.SlotConflict, unavailable[empBooked]);

        // Now verify hold_conflict when the only eligible employee is needed by an existing unassigned hold.
        var holdStore = new SpyAppointmentStore(Tokyo)
        {
            ClusterItems =
            [
                new AppointmentClusterItem(Guid.NewGuid(), null, startUtc, endUtc, 60, [ServiceId])
            ],
            EmployeeOptions = [new AppointmentEmployeeOption(empHoldBlocked, "E5", "Emi")]
        };
        var holdData = new VisitData(
            Tokyo,
            [new OfferingTime(60, null, 0)],
            0,
            0,
            [new VisitStaff(empHoldBlocked, [ServiceId], [new WorkingPeriod(9 * 60, 18 * 60)], null)]);

        var holdScheduler = new AppointmentScheduler(holdStore, new VisitQuery(new StaticVisitReader(holdData)), TimeProvider.System, new AppointmentOptions());
        var holdCheck = await holdScheduler.CheckAsync(
            new CheckAppointmentInput(OrgId, BranchId, startLocal, null, [ServiceId], null),
            CancellationToken.None);

        Assert.True(holdCheck.IsSuccess);
        Assert.Empty(holdCheck.Value!.EligibleEmployees);
        Assert.False(holdCheck.Value.HasUnassignedPlace);
        Assert.Single(holdCheck.Value.UnavailableEmployees!);
        Assert.Equal(UnavailableEmployeeReason.HoldConflict, holdCheck.Value.UnavailableEmployees![0].Reason);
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

    private sealed class SpyAppointmentStore(TimeZoneInfo zone) : IAppointmentStore
    {
        public Guid? LastOwnMemberId { get; private set; }
        public AppointmentListFilter? LastFilter { get; private set; }
        public IReadOnlyList<AppointmentClusterItem> ClusterItems { get; init; } = [];
        public IReadOnlyList<AppointmentEmployeeOption> EmployeeOptions { get; init; } = [];

        public Task<TimeZoneInfo?> GetBranchTimeZoneAsync(Guid organizationId, Guid branchId, CancellationToken ct) =>
            Task.FromResult<TimeZoneInfo?>(zone);

        public Task<IReadOnlyList<AppointmentClusterItem>> LoadOverlapClusterReadOnlyAsync(
            Guid organizationId, Guid branchId, DateTimeOffset startUtc, DateTimeOffset cleanupEndUtc, CancellationToken ct) =>
            Task.FromResult(ClusterItems);

        public Task<IReadOnlyList<AppointmentEmployeeOption>> GetEmployeeOptionsAsync(
            Guid organizationId, Guid[] employeeIds, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AppointmentEmployeeOption>>(
                EmployeeOptions.Where(e => employeeIds.Contains(e.Id)).ToArray());

        public Task<AppointmentView?> GetByIdAsync(Guid organizationId, Guid branchId, Guid appointmentId, Guid? ownMemberId, CancellationToken ct) =>
            Task.FromResult<AppointmentView?>(null);

        public Task<PagedAppointmentsResult> ListAsync(
            Guid organizationId, Guid branchId, AppointmentListFilter filter, Guid? ownMemberId, int page, int pageSize, TimeZoneInfo branchTimeZone, CancellationToken ct)
        {
            LastOwnMemberId = ownMemberId;
            LastFilter = filter;
            return Task.FromResult(new PagedAppointmentsResult([], page, pageSize, 0, branchTimeZone.Id));
        }

        public Task<CalendarAppointmentsResult> ListCalendarAsync(
            Guid organizationId, Guid branchId, AppointmentListFilter filter, Guid? ownMemberId, TimeZoneInfo branchTimeZone, CancellationToken ct)
        {
            LastOwnMemberId = ownMemberId;
            LastFilter = filter;
            return Task.FromResult(new CalendarAppointmentsResult([], branchTimeZone.Id));
        }

        public Task<IReadOnlyList<AppointmentSummary>> ListUnassignedAsync(
            Guid organizationId, Guid branchId, DateTimeOffset? windowStartUtc, DateTimeOffset? windowEndUtc, TimeZoneInfo branchTimeZone, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AppointmentSummary>>([]);

        public Task<OperationResult<T>> ExecuteBranchLockedAsync<T>(
            Guid organizationId, Guid branchId, Func<IAppointmentTransaction, Task<OperationResult<T>>> work, CancellationToken ct) =>
            Task.FromResult(OperationResult<T>.Failure(AppointmentErrors.NotFound));
    }
}
