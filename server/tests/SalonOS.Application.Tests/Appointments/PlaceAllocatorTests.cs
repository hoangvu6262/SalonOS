using SalonOS.Domain.Appointments;
using Xunit;

namespace SalonOS.Application.Tests.Appointments;

public sealed class PlaceAllocatorTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 29, 1, 0, 0, TimeSpan.Zero); // 10:00 JST
    private static DateTimeOffset At(int minutes) => BaseTime.AddMinutes(minutes);

    [Fact]
    public void FourEligibleWithTwoNamedAndOneHoldLeavesOnePlace()
    {
        var e1 = Guid.NewGuid();
        var e2 = Guid.NewGuid();
        var e3 = Guid.NewGuid();
        var e4 = Guid.NewGuid();
        var all = new[] { e1, e2, e3, e4 };

        var cluster = new List<ReservedSlot>
        {
            new(Guid.NewGuid(), e1, At(0), At(60), all),
            new(Guid.NewGuid(), e2, At(0), At(60), all),
            new(Guid.NewGuid(), null, At(0), At(60), all)
        };

        var fourth = new ReservedSlot(Guid.NewGuid(), null, At(0), At(60), all);
        Assert.Equal(AllocationOutcome.Allowed, PlaceAllocator.Evaluate(cluster, fourth, null, 20));

        cluster.Add(fourth);
        var fifth = new ReservedSlot(Guid.NewGuid(), null, At(0), At(60), all);
        Assert.Equal(AllocationOutcome.NoPlaceAvailable, PlaceAllocator.Evaluate(cluster, fifth, null, 20));
    }

    [Fact]
    public void TwoFreeStaffWithOnlyOneQualifiedAllowsOnlyOneHold()
    {
        var qualified = Guid.NewGuid();
        var existingHold = new ReservedSlot(Guid.NewGuid(), null, At(0), At(60), [qualified]);
        var secondHold = new ReservedSlot(Guid.NewGuid(), null, At(30), At(90), [qualified]);

        Assert.Equal(AllocationOutcome.NoPlaceAvailable, PlaceAllocator.Evaluate([existingHold], secondHold, null, 20));
    }

    [Fact]
    public void ConvertingUnassignedHoldToNamedEmployeeNeverDoubleCounts()
    {
        var soleEmployee = Guid.NewGuid();
        var holdId = Guid.NewGuid();
        var existingHold = new ReservedSlot(holdId, null, At(0), At(60), [soleEmployee]);
        var assignedCandidate = new ReservedSlot(holdId, soleEmployee, At(0), At(60), [soleEmployee]);

        Assert.Equal(AllocationOutcome.NoPlaceAvailable, PlaceAllocator.Evaluate([existingHold], assignedCandidate, null, 20));
        Assert.Equal(AllocationOutcome.Allowed, PlaceAllocator.Evaluate([existingHold], assignedCandidate, holdId, 20));
    }

    [Fact]
    public void RespectsZeroAndCleanupBufferBoundaries()
    {
        var employee = Guid.NewGuid();
        // Zero buffer: 10:00 - 11:30 -> 11:30 allowed
        var zeroBuffer = new ReservedSlot(Guid.NewGuid(), employee, At(0), At(90), [employee]);
        var nextAt1130 = new ReservedSlot(Guid.NewGuid(), employee, At(90), At(150), [employee]);
        Assert.Equal(AllocationOutcome.Allowed, PlaceAllocator.Evaluate([zeroBuffer], nextAt1130, null, 20));

        // 15-minute cleanup: 10:00 - 11:45 -> 11:30 rejected, 11:45 allowed
        var withCleanup = new ReservedSlot(Guid.NewGuid(), employee, At(0), At(105), [employee]);
        Assert.Equal(AllocationOutcome.SlotUnavailable, PlaceAllocator.Evaluate([withCleanup], nextAt1130, null, 20));

        var nextAt1145 = new ReservedSlot(Guid.NewGuid(), employee, At(105), At(165), [employee]);
        Assert.Equal(AllocationOutcome.Allowed, PlaceAllocator.Evaluate([withCleanup], nextAt1145, null, 20));
    }

    [Fact]
    public void BrokenLegacyHoldWithNoEligibleStaffDoesNotBlockNewRequests()
    {
        var employee = Guid.NewGuid();
        var brokenHold = new ReservedSlot(Guid.NewGuid(), null, At(0), At(60), []);
        var candidate = new ReservedSlot(Guid.NewGuid(), employee, At(0), At(60), [employee]);

        Assert.Equal(AllocationOutcome.Allowed, PlaceAllocator.Evaluate([brokenHold], candidate, null, 20));
    }

    [Fact]
    public void FailsClosedWhenUnassignedClusterExceedsBound()
    {
        var employees = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        var cluster = Enumerable.Range(0, 3)
            .Select(_ => new ReservedSlot(Guid.NewGuid(), null, At(0), At(60), employees))
            .ToArray();
        var candidate = new ReservedSlot(Guid.NewGuid(), null, At(0), At(60), employees);

        Assert.Equal(AllocationOutcome.ClusterTooLarge, PlaceAllocator.Evaluate(cluster, candidate, null, 3));
    }
}
