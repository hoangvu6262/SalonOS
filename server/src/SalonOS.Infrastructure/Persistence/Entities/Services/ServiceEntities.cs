using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SalonOS.Infrastructure.Persistence.Entities.Services;

[Table("services", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(Id))]
public sealed class ServiceEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("id")] public Guid Id { get; set; }
    [Column("code")] public required string Code { get; set; }
    [Column("name")] public required string Name { get; set; }
    [Column("default_minutes")] public int? DefaultMinutes { get; set; }
    [Column("is_active")] public bool IsActive { get; set; }
    [Column("version")] public long Version { get; set; } = 1;
}

[Table("branch_services", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(ServiceId))]
public sealed class BranchServiceEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("service_id")] public Guid ServiceId { get; set; }
    [Column("enabled")] public bool Enabled { get; set; }
    [Column("duration_minutes")] public int? DurationMinutes { get; set; }
    [Column("buffer_minutes")] public int? BufferMinutes { get; set; }
    [Column("version")] public long Version { get; set; } = 1;
}

[Table("employee_services", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(ServiceId), nameof(EmployeeId))]
public sealed class EmployeeServiceEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("service_id")] public Guid ServiceId { get; set; }
    [Column("employee_id")] public Guid EmployeeId { get; set; }
}

[Table("organization_booking_settings", Schema = "public")]
[PrimaryKey(nameof(OrganizationId))]
public sealed class OrganizationBookingSettingsEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("buffer_minutes")] public int BufferMinutes { get; set; }
    [Column("version")] public long Version { get; set; } = 1;
}

[Table("branch_booking_settings", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId))]
public sealed class BranchBookingSettingsEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("buffer_minutes")] public int? BufferMinutes { get; set; }
    [Column("version")] public long Version { get; set; } = 1;
    [Column("schedule_version")] public long ScheduleVersion { get; set; } = 1;
}
