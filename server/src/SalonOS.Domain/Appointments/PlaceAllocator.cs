namespace SalonOS.Domain.Appointments;

public sealed record ReservedSlot(
    Guid AppointmentId,
    Guid? EmployeeId,
    DateTimeOffset StartUtc,
    DateTimeOffset CleanupEndUtc,
    Guid[] EligibleEmployeeIds);

public enum AllocationOutcome
{
    Allowed,
    SlotUnavailable,
    NoPlaceAvailable,
    ClusterTooLarge
}

public static class PlaceAllocator
{
    public static bool Overlaps(DateTimeOffset startA, DateTimeOffset endA, DateTimeOffset startB, DateTimeOffset endB) =>
        startA < endB && startB < endA;

    public static AllocationOutcome Evaluate(
        IReadOnlyList<ReservedSlot> activeCluster,
        ReservedSlot candidate,
        Guid? excludeAppointmentId,
        int maxUnassignedCluster)
    {
        if (maxUnassignedCluster <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxUnassignedCluster));

        var namedSlots = new List<(Guid EmployeeId, DateTimeOffset StartUtc, DateTimeOffset EndUtc)>();
        var unassignedSlots = new List<ReservedSlot>();

        foreach (var slot in activeCluster)
        {
            if (excludeAppointmentId.HasValue && slot.AppointmentId == excludeAppointmentId.Value)
                continue;

            if (slot.EmployeeId is { } employeeId)
            {
                namedSlots.Add((employeeId, slot.StartUtc, slot.CleanupEndUtc));
            }
            else if (slot.EligibleEmployeeIds.Length > 0)
            {
                unassignedSlots.Add(slot);
            }
        }

        if (candidate.EmployeeId is { } targetEmployee)
        {
            foreach (var named in namedSlots)
            {
                if (named.EmployeeId == targetEmployee &&
                    Overlaps(named.StartUtc, named.EndUtc, candidate.StartUtc, candidate.CleanupEndUtc))
                {
                    return AllocationOutcome.SlotUnavailable;
                }
            }

            namedSlots.Add((targetEmployee, candidate.StartUtc, candidate.CleanupEndUtc));
        }
        else
        {
            if (candidate.EligibleEmployeeIds.Length == 0)
                return AllocationOutcome.NoPlaceAvailable;

            unassignedSlots.Add(candidate);
        }

        if (unassignedSlots.Count == 0)
            return AllocationOutcome.Allowed;

        if (unassignedSlots.Count > maxUnassignedCluster)
            return AllocationOutcome.ClusterTooLarge;

        var ordered = unassignedSlots
            .OrderBy(s => s.StartUtc)
            .ThenBy(s => s.EligibleEmployeeIds.Length)
            .ThenBy(s => s.AppointmentId)
            .ToArray();

        return CanAssignAll(ordered, 0, namedSlots)
            ? AllocationOutcome.Allowed
            : AllocationOutcome.NoPlaceAvailable;
    }

    private static bool CanAssignAll(
        ReservedSlot[] unassigned,
        int index,
        List<(Guid EmployeeId, DateTimeOffset StartUtc, DateTimeOffset EndUtc)> occupied)
    {
        if (index == unassigned.Length)
            return true;

        var current = unassigned[index];
        foreach (var employeeId in current.EligibleEmployeeIds)
        {
            var conflict = false;
            for (var i = 0; i < occupied.Count; i++)
            {
                var slot = occupied[i];
                if (slot.EmployeeId == employeeId &&
                    Overlaps(slot.StartUtc, slot.EndUtc, current.StartUtc, current.CleanupEndUtc))
                {
                    conflict = true;
                    break;
                }
            }

            if (conflict)
                continue;

            occupied.Add((employeeId, current.StartUtc, current.CleanupEndUtc));
            if (CanAssignAll(unassigned, index + 1, occupied))
                return true;
            occupied.RemoveAt(occupied.Count - 1);
        }

        return false;
    }
}
