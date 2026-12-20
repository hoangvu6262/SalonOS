namespace SalonOS.Domain.Catalogs;

public sealed record CustomerSourceTerms(string Name, string Note, decimal? Percentage, decimal? FixedFee, string? Currency)
{
    public CustomerSourceTerms Normalize() => this with
    {
        Name = Name.Trim(), Note = Note.Trim(), Currency = Currency?.Trim().ToUpperInvariant()
    };

    public Dictionary<string, string[]> Validate()
    {
        var errors = CatalogDefinition.Validate(Name, Note, Percentage);
        if (!CatalogDefinition.ValidAmount(FixedFee, CatalogDefinition.MaximumAmount))
            errors["fixedFee"] = ["catalogs.invalid_amount"];
        var validCurrency = Currency is { Length: CatalogDefinition.CurrencyLength } && Currency.All(char.IsAsciiLetterUpper);
        if (FixedFee > 0 && !validCurrency || FixedFee == 0 && Currency is not null)
            errors["currency"] = ["catalogs.invalid_currency"];
        return errors;
    }
}
