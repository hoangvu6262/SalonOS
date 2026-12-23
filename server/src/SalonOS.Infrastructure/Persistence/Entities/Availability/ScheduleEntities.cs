using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SalonOS.Infrastructure.Persistence.Entities.Availability;

[Table("employee_working_hours", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(EmployeeId), nameof(Weekday), nameof(StartMinute))]
public sealed class EmployeeWorkingHoursEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("employee_id")] public Guid EmployeeId { get; set; }
    [Column("weekday")] public int Weekday { get; set; }
    [Column("start_minute")] public int StartMinute { get; set; }
    [Column("end_minute")] public int EndMinute { get; set; }
}

[Table("employee_schedule_exceptions", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(EmployeeId), nameof(Day))]
public sealed class EmployeeScheduleExceptionEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("employee_id")] public Guid EmployeeId { get; set; }
    [Column("day")] public DateOnly Day { get; set; }
    [Column("day_off")] public bool DayOff { get; set; }
}

[Table("employee_schedule_exception_periods", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(EmployeeId), nameof(Day), nameof(StartMinute))]
public sealed class EmployeeScheduleExceptionPeriodEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("employee_id")] public Guid EmployeeId { get; set; }
    [Column("day")] public DateOnly Day { get; set; }
    [Column("start_minute")] public int StartMinute { get; set; }
    [Column("end_minute")] public int EndMinute { get; set; }
}
