namespace SalonOS.Domain.Employees;

public readonly record struct EffectivePeriod(DateOnly From, DateOnly? To)
{
    public bool IsValid => To is null || To >= From;

    public bool Overlaps(EffectivePeriod other) =>
        (To is null || other.From <= To) && (other.To is null || From <= other.To);
}
