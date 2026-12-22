using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SalonOS.Infrastructure.Persistence.Entities.Gmail;

[Table("gmail_booking_sources", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(ConnectionId), nameof(Provider))]
public sealed class GmailBookingSource
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("connection_id")] public Guid ConnectionId { get; set; }
    [Column("provider")] public required string Provider { get; set; }
    [Column("customer_source_id")] public Guid CustomerSourceId { get; set; }
    [Column("enabled")] public bool Enabled { get; set; }
}

[Table("gmail_branch_mappings", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(ConnectionId), nameof(Provider), nameof(Id))]
public sealed class GmailBranchMapping
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("connection_id")] public Guid ConnectionId { get; set; }
    [Column("provider")] public required string Provider { get; set; }
    [Column("id")] public Guid Id { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("store_id")] public string? StoreId { get; set; }
    [Column("salon_name")] public string? SalonName { get; set; }
    [Column("address")] public string? Address { get; set; }
}

[Table("gmail_staff_aliases", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(ConnectionId), nameof(Provider), nameof(EmployeeId), nameof(NormalizedAlias))]
public sealed class GmailStaffAlias
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("connection_id")] public Guid ConnectionId { get; set; }
    [Column("provider")] public required string Provider { get; set; }
    [Column("employee_id")] public Guid EmployeeId { get; set; }
    [Column("alias")] public required string Alias { get; set; }
    [Column("normalized_alias")] public required string NormalizedAlias { get; set; }
}
