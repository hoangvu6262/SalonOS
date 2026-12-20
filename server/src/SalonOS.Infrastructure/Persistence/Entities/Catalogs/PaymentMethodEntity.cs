namespace SalonOS.Infrastructure.Persistence.Entities.Catalogs;

public sealed class PaymentMethodEntity
{
    public required Guid OrganizationId { get; init; }
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; set; }
    public string NormalizedName { get; private set; } = null!;
    public required string Note { get; set; }
    public required decimal Percentage { get; set; }
    public bool IsActive { get; set; } = true;
    public long Version { get; set; } = 1;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
}
