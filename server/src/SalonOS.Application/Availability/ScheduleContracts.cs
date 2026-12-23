using SalonOS.Domain.Availability;
using SalonOS.Application.Common;

namespace SalonOS.Application.Availability;

public sealed record WeekEdit(DayOfWeek Weekday, WorkingPeriod[] Periods);
public sealed record DateEdit(DateOnly Day, bool DayOff, bool Remove, WorkingPeriod[] Periods);
public sealed record ScheduleEdit(long ExpectedVersion, WeekEdit[] Week, DateEdit? Exception)
{
    public bool Valid() => ExpectedVersion >= 0 && Week != null && (Exception is { } x
        ? Week.Length == 0 && x.Day != default && x.Periods != null && !(x.DayOff && x.Remove) &&
          (x.Remove || x.DayOff ? x.Periods.Length == 0 : x.Periods.Length > 0 && WorkingPeriod.Valid(x.Periods))
        : Week.Length > 0 && Week.All(w => w?.Periods != null) && Week.Select(w => w.Weekday).Distinct().Count() == Week.Length &&
          Week.All(w => Enum.IsDefined(w.Weekday) && WorkingPeriod.Valid(w.Periods)));
}
public sealed record ScheduleRow(Guid EmployeeId, string Name, WeekEdit[] Week, DateEdit[] Exceptions);
public sealed record ScheduleView(long Version, ScheduleRow[] Rows);
public interface IScheduleStore
{
    Task<ScheduleView> ReadAsync(Guid org, Guid branch, DateOnly weekOf, Guid? ownMember, CancellationToken ct, bool singleDay = false);
    Task<OperationResult<long>> SaveAsync(Guid org, Guid branch, Guid employee, ScheduleEdit edit, CancellationToken ct);
}

public static class ScheduleErrors
{
    public static readonly ApplicationError Stale = new("availability.stale_version", "Reload the schedule.", ErrorKind.Conflict);
    public static readonly ApplicationError Invalid = new("availability.invalid", "Check the working periods.", ErrorKind.Validation);
}
