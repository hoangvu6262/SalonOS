namespace SalonOS.Domain.Catalogs;

public static class CatalogDefinition
{
    public const int NameLimit = 64;
    public const int NoteLimit = 512;
    public const int AmountScale = 4;
    public const int CurrencyLength = 3;
    public const decimal MaximumAmount = 999_999_999_999_999.9999m;
    public const decimal MaximumPercent = 100m;

    public static Dictionary<string, string[]> Validate(string name, string note, decimal? percentage)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name)) errors["name"] = ["catalogs.name_required"];
        else if (name.Trim().Length > NameLimit) errors["name"] = ["catalogs.name_length"];
        if (note.Trim().Length > NoteLimit) errors["note"] = ["catalogs.note_length"];
        if (!ValidAmount(percentage, MaximumPercent)) errors["percentage"] = ["catalogs.invalid_percent"];
        return errors;
    }

    public static bool ValidAmount(decimal? amount, decimal maximum) =>
        amount is decimal value && value >= 0 && value <= maximum && value.Scale <= AmountScale;
}
