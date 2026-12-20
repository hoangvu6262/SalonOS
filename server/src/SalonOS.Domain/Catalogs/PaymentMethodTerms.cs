namespace SalonOS.Domain.Catalogs;

public sealed record PaymentMethodTerms(string Name, string Note, decimal? Percentage)
{
    public PaymentMethodTerms Normalize() => this with { Name = Name.Trim(), Note = Note.Trim() };

    public Dictionary<string, string[]> Validate() => CatalogDefinition.Validate(Name, Note, Percentage);
}
