using SalonOS.Application.Availability;

namespace SalonOS.Api.Contracts.Availability;

public sealed record ScheduleDto(long ExpectedVersion, WeekEdit[] Week, DateEdit? Exception);
public sealed record VisitDto(DateTime LocalStart, Guid[] ServiceIds, Guid? EmployeeId);
