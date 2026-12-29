using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Appointments;
using SalonOS.Application.Availability.CheckVisit;
using SalonOS.Application.Common;
using SalonOS.Domain.Appointments;
using SalonOS.Domain.Availability;
using SalonOS.Domain.Services;
using Xunit;

namespace SalonOS.Application.Tests.Appointments;

public sealed class AppointmentSchedulerTests
{
    private static readonly TimeZoneInfo Tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
    private static readonly Guid OrgId = Guid.NewGuid();
    private static readonly Guid BranchId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid ServiceId = Guid.NewGuid();
    private static readonly Guid Employee1 = Guid.NewGuid();

    private static AppointmentScheduler CreateScheduler(
        FakeAppointmentStore store,
        int? serviceMinutes = 60,
        int? serviceBuffer = 0,
        int branchBuffer = 0)
    {
        var reader = new FakeVisitReader(new VisitData(
            Tokyo,
            [new OfferingTime(serviceMinutes, null, serviceBuffer)],
            branchBuffer,
            0,
            [new VisitStaff(Employee1, [ServiceId], [new WorkingPeriod(9 * 60, 18 * 60)], null)]));
        return new AppointmentScheduler(store, new VisitQuery(reader), TimeProvider.System, new AppointmentOptions());
    }

    [Fact]
    public async Task CreateReplaysSameRequestIdWithoutDoubleInserting()
    {
        var store = new FakeAppointmentStore(Tokyo);
        var scheduler = CreateScheduler(store);
        var requestId = Guid.NewGuid();
        var cmd = new ScheduleCreateCommand(
            OrgId, BranchId, ActorId, requestId, CustomerId, Employee1,
            new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], false, "First visit");

        var first = await scheduler.CreateAsync(cmd, CancellationToken.None);
        var second = await scheduler.CreateAsync(cmd, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(first.Value!.Id, second.Value!.Id);
        Assert.Equal(1, store.InsertCount);
    }

    [Fact]
    public async Task CreateRejectsInvalidEndAndMissingDuration()
    {
        var store = new FakeAppointmentStore(Tokyo);
        var scheduler = CreateScheduler(store, serviceMinutes: null);

        var missing = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, Employee1,
                new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], false, null),
            CancellationToken.None);
        Assert.False(missing.IsSuccess);
        Assert.Equal("missing_duration", missing.Error!.Code);

        var invalidEnd = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, Employee1,
                new DateTime(2026, 12, 29, 10, 0, 0), new DateTime(2026, 12, 29, 9, 30, 0),
                [ServiceId], false, null),
            CancellationToken.None);
        Assert.False(invalidEnd.IsSuccess);
        Assert.Equal(AppointmentErrors.InvalidEnd.Code, invalidEnd.Error!.Code);

        var explicitEnd = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, Employee1,
                new DateTime(2026, 12, 29, 10, 0, 0), new DateTime(2026, 12, 29, 11, 15, 0),
                [ServiceId], true, null),
            CancellationToken.None);
        Assert.True(explicitEnd.IsSuccess);
        Assert.Equal(75, explicitEnd.Value!.DurationMinutes);
        Assert.Equal(AppointmentStatus.Confirmed, explicitEnd.Value.Status);
    }

    [Fact]
    public async Task MoveIntoConflictLeavesOriginalSlotIntact()
    {
        var store = new FakeAppointmentStore(Tokyo);
        var scheduler = CreateScheduler(store);

        var a1 = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, Employee1,
                new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], true, null),
            CancellationToken.None);
        var a2 = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, Employee1,
                new DateTime(2026, 12, 29, 12, 0, 0), null, [ServiceId], true, null),
            CancellationToken.None);

        var failedMove = await scheduler.MoveAsync(
            ActorId,
            new MoveAppointmentInput(OrgId, BranchId, a2.Value!.Id, a2.Value.Version, new DateTime(2026, 12, 29, 10, 30, 0), null, null),
            CancellationToken.None);

        Assert.False(failedMove.IsSuccess);
        Assert.Equal(AppointmentErrors.SlotUnavailable.Code, failedMove.Error!.Code);
        Assert.Equal(0, store.UpdateCount);
    }

    [Fact]
    public async Task AssignUnassignedHoldToSoleEligibleEmployeeDoesNotDoubleCount()
    {
        var store = new FakeAppointmentStore(Tokyo);
        var scheduler = CreateScheduler(store);

        var hold = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, null,
                new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], false, null),
            CancellationToken.None);
        Assert.True(hold.IsSuccess);
        Assert.Equal(AppointmentStatus.PendingAssignment, hold.Value!.Status);

        var secondHold = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, null,
                new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], false, null),
            CancellationToken.None);
        Assert.False(secondHold.IsSuccess);
        Assert.Equal(AppointmentErrors.NoPlaceAvailable.Code, secondHold.Error!.Code);

        var assigned = await scheduler.AssignAsync(
            ActorId,
            new AssignAppointmentInput(OrgId, BranchId, hold.Value.Id, hold.Value.Version, Employee1, true),
            CancellationToken.None);
        Assert.True(assigned.IsSuccess);
        Assert.Equal(AppointmentStatus.Confirmed, assigned.Value!.Status);
        Assert.Equal(Employee1, assigned.Value.EmployeeId);
    }

    [Fact]
    public async Task CancelFreesSlotAndPreservesHistory()
    {
        var store = new FakeAppointmentStore(Tokyo);
        var scheduler = CreateScheduler(store);

        var created = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, Employee1,
                new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], true, null),
            CancellationToken.None);
        Assert.True(created.IsSuccess);

        var cancelled = await scheduler.CancelAsync(
            ActorId,
            new CancelAppointmentInput(OrgId, BranchId, created.Value!.Id, created.Value.Version, "Client rescheduled"),
            CancellationToken.None);
        Assert.True(cancelled.IsSuccess);
        Assert.Equal(AppointmentStatus.Cancelled, cancelled.Value!.Status);
        Assert.Equal(2, cancelled.Value.History.Count);
        Assert.Equal(AppointmentEventType.Cancelled, cancelled.Value.History[^1].EventType);

        var rebooked = await scheduler.CreateAsync(
            new ScheduleCreateCommand(
                OrgId, BranchId, ActorId, Guid.NewGuid(), CustomerId, Employee1,
                new DateTime(2026, 12, 29, 10, 0, 0), null, [ServiceId], true, null),
            CancellationToken.None);
        Assert.True(rebooked.IsSuccess);
    }

    private sealed class FakeVisitReader(VisitData data) : IVisitReader
    {
        public Task<VisitData?> LoadAsync(VisitInput input, CancellationToken ct) => Task.FromResult<VisitData?>(data);
    }

    private sealed class FakeAppointmentStore(TimeZoneInfo zone) : IAppointmentStore, IAppointmentTransaction
    {
        private readonly Dictionary<Guid, AppointmentView> _items = new();
        public int InsertCount { get; private set; }
        public int UpdateCount { get; private set; }

        public Task<TimeZoneInfo?> GetBranchTimeZoneAsync(Guid organizationId, Guid branchId, CancellationToken ct) =>
            Task.FromResult<TimeZoneInfo?>(zone);

        public Task<IReadOnlyList<AppointmentClusterItem>> LoadOverlapClusterReadOnlyAsync(
            Guid organizationId, Guid branchId, DateTimeOffset startUtc, DateTimeOffset cleanupEndUtc, CancellationToken ct) =>
            LoadOverlapClusterAsync(organizationId, branchId, startUtc, cleanupEndUtc, ct);

        public Task<IReadOnlyList<AppointmentEmployeeOption>> GetEmployeeOptionsAsync(
            Guid organizationId, Guid[] employeeIds, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<AppointmentEmployeeOption>>(
                employeeIds.Select(id => new AppointmentEmployeeOption(id, "EMP", "Staff")).ToArray());

        public Task<AppointmentView?> GetByIdAsync(Guid organizationId, Guid branchId, Guid appointmentId, Guid? ownMemberId, CancellationToken ct) =>
            Task.FromResult(_items.GetValueOrDefault(appointmentId));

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
            work(this);

        public Task<AppointmentView?> FindByRequestIdAsync(Guid organizationId, Guid branchId, Guid requestId, CancellationToken ct) =>
            Task.FromResult(_items.Values.SingleOrDefault(x => x.RequestId == requestId));

        public Task<AppointmentRecord?> GetForUpdateAsync(Guid organizationId, Guid branchId, Guid appointmentId, CancellationToken ct)
        {
            if (!_items.TryGetValue(appointmentId, out var x)) return Task.FromResult<AppointmentRecord?>(null);
            return Task.FromResult<AppointmentRecord?>(new AppointmentRecord(
                x.Id, x.OrganizationId, x.BranchId, x.CustomerId, x.EmployeeId, x.Status,
                x.StartAt, x.ServiceEndAt, x.CleanupEndAt, x.DurationMinutes, x.CleanupMinutes,
                x.Notes, x.RequestId, x.CreatedByMemberId, x.CreatedAt, x.UpdatedAt, x.Version, x.ServiceIds));
        }

        public Task<IReadOnlyList<AppointmentClusterItem>> LoadOverlapClusterAsync(
            Guid organizationId, Guid branchId, DateTimeOffset startUtc, DateTimeOffset cleanupEndUtc, CancellationToken ct)
        {
            var active = _items.Values.Where(x => AppointmentStatus.IsActive(x.Status)).ToList();
            var min = startUtc;
            var max = cleanupEndUtc;
            var picked = new Dictionary<Guid, AppointmentClusterItem>();
            bool expanded;
            do
            {
                expanded = false;
                foreach (var x in active)
                {
                    if (picked.ContainsKey(x.Id)) continue;
                    if (!PlaceAllocator.Overlaps(min, max, x.StartAt, x.CleanupEndAt)) continue;
                    picked[x.Id] = new(x.Id, x.EmployeeId, x.StartAt, x.CleanupEndAt, x.DurationMinutes, x.ServiceIds);
                    if (x.StartAt < min) min = x.StartAt;
                    if (x.CleanupEndAt > max) max = x.CleanupEndAt;
                    expanded = true;
                }
            } while (expanded);

            return Task.FromResult<IReadOnlyList<AppointmentClusterItem>>(picked.Values.ToArray());
        }

        public Task<OperationResult<AppointmentView>> InsertAsync(
            AppointmentInsert a, AppointmentHistoryInsert h, CancellationToken ct)
        {
            InsertCount++;
            var view = new AppointmentView(
                a.Id, a.OrganizationId, a.BranchId, a.CustomerId, a.EmployeeId, a.Status,
                a.StartAt, a.ServiceEndAt, a.CleanupEndAt, a.DurationMinutes, a.CleanupMinutes,
                a.Notes, a.RequestId, a.CreatedByMemberId, a.Now, a.Now, 1, a.ServiceIds,
                [new(h.Id, h.EventType, h.ActorMemberId, h.OccurredAt, h.Reason, h.PreviousStatus, h.NewStatus,
                    h.PreviousEmployeeId, h.NewEmployeeId, h.PreviousStartAt, h.NewStartAt)]);
            _items[a.Id] = view;
            return Task.FromResult(OperationResult<AppointmentView>.Success(view));
        }

        public Task<OperationResult<AppointmentView>> UpdateAsync(
            AppointmentUpdate u, AppointmentHistoryInsert h, CancellationToken ct)
        {
            UpdateCount++;
            var cur = _items[u.Id];
            var history = cur.History.Append(new AppointmentHistoryEntry(
                h.Id, h.EventType, h.ActorMemberId, h.OccurredAt, h.Reason, h.PreviousStatus, h.NewStatus,
                h.PreviousEmployeeId, h.NewEmployeeId, h.PreviousStartAt, h.NewStartAt)).ToArray();
            var next = cur with
            {
                EmployeeId = u.EmployeeId,
                Status = u.Status,
                StartAt = u.StartAt,
                ServiceEndAt = u.ServiceEndAt,
                CleanupEndAt = u.CleanupEndAt,
                DurationMinutes = u.DurationMinutes,
                CleanupMinutes = u.CleanupMinutes,
                UpdatedAt = u.Now,
                Version = cur.Version + 1,
                ServiceIds = u.ReplaceServiceIds ?? cur.ServiceIds,
                History = history
            };
            _items[u.Id] = next;
            return Task.FromResult(OperationResult<AppointmentView>.Success(next));
        }
    }
}
