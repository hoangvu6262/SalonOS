using SalonOS.Application.Common;
using SalonOS.Domain.Availability;
using SalonOS.Domain.Services;

namespace SalonOS.Application.Availability.CheckVisit;

public sealed record VisitStaff(Guid Id, Guid[] Services, WorkingPeriod[] Week, WorkingPeriod[]? Replacement);
public sealed record VisitInput(Guid OrganizationId, Guid BranchId, DateTime LocalStart, Guid[] ServiceIds,
    Guid? EmployeeId);
public sealed record VisitData(TimeZoneInfo Zone, OfferingTime[] Lines, int? BranchBuffer, int OrganizationBuffer,
    VisitStaff[] Staff);
public sealed record VisitResult(Guid[] EmployeeIds, VisitWindow Window);
public sealed record VisitInspection(Guid[] EmployeeIds, VisitWindow Window, VisitStaff[] Staff);
public interface IVisitReader
{
    Task<VisitData?> LoadAsync(VisitInput input, CancellationToken ct);
}
public sealed class VisitQuery(IVisitReader reader)
{
    public static Guid[] Eligible(IEnumerable<VisitStaff> staff, Guid[] ids, Guid? named,
        VisitWindow window, TimeZoneInfo zone) =>
        staff.Where(s => (named == null || named == s.Id) && ids.All(id => s.Services.Contains(id)) &&
            VisitEligibility.Fits(window, s.Replacement ?? s.Week, zone)).Select(s => s.Id).Distinct().ToArray();

    public async Task<OperationResult<VisitResult>> CheckAsync(VisitInput input, int? emailMinutes, CancellationToken ct) =>
        (await InspectAsync(input, emailMinutes, ct)).Map(r => new VisitResult(r.EmployeeIds, r.Window));

    private async Task<Guid[]> EligibleForWindowAsync(VisitInput input, VisitData data, VisitWindow window, CancellationToken ct)
    {
        var lastServiceDay = TimeZoneInfo.ConvertTime(window.ServiceEndUtc.AddTicks(-1), data.Zone).Date;
        if (lastServiceDay == input.LocalStart.Date)
            return Eligible(data.Staff, input.ServiceIds, input.EmployeeId, window, data.Zone);

        // A visit crossing midnight needs uninterrupted service by the same employee on both dates.
        // Cleanup alone never requires the next shift.
        var midnight = input.LocalStart.Date.AddDays(1);
        if (lastServiceDay != midnight || data.Zone.IsInvalidTime(midnight) || data.Zone.IsAmbiguousTime(midnight))
            return [];

        var boundary = TimeZoneInfo.ConvertTimeToUtc(midnight, data.Zone);
        var before = Eligible(data.Staff, input.ServiceIds, input.EmployeeId,
            window with { ServiceEndUtc = boundary }, data.Zone);
        if (before.Length == 0) return [];

        var next = await reader.LoadAsync(input with { LocalStart = midnight }, ct);
        if (next is null || next.Lines.Length != input.ServiceIds.Length || next.Zone.Id != data.Zone.Id) return [];
        var after = Eligible(next.Staff, input.ServiceIds, input.EmployeeId,
            window with { StartUtc = boundary }, data.Zone);
        return before.Intersect(after).ToArray();
    }

    public async Task<OperationResult<VisitInspection>> InspectAsync(VisitInput input, int? emailMinutes, CancellationToken ct)
    {
        static OperationResult<VisitInspection> Invalid(string code) =>
            OperationResult<VisitInspection>.Failure(new(code, "Check the visit details.", ErrorKind.Validation));
        var ids = input.ServiceIds;
        if (input.LocalStart == default || input.LocalStart.Date == DateTime.MaxValue.Date) return Invalid("invalid_local_time");
        if (ids == null || ids.Length == 0 || ids.Distinct().Count() != ids.Length) return Invalid("invalid_services");
        VisitData? data;
        try { data = await reader.LoadAsync(input, ct); }
        catch (TimeZoneNotFoundException) { return Invalid("invalid_time_zone"); }
        catch (InvalidTimeZoneException) { return Invalid("invalid_time_zone"); }
        if (data == null || data.Lines.Length != ids.Length) return Invalid("unavailable_service");
        try
        {
            var timing = VisitTiming.Calculate(data.Lines, emailMinutes, data.BranchBuffer, data.OrganizationBuffer);
            if (timing == null) return Invalid("missing_duration");
            var window = VisitEligibility.Window(input.LocalStart, data.Zone, timing);
            var eligible = await EligibleForWindowAsync(input, data, window, ct);
            return OperationResult<VisitInspection>.Success(new(eligible, window, data.Staff));
        }
        catch (OverflowException) { return Invalid("invalid_duration"); }
        catch (ArgumentException) { return Invalid("invalid_local_time"); }
    }
}
