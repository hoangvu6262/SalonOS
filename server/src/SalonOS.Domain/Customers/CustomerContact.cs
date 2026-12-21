using System.Net.Mail;
using System.Text.RegularExpressions;

namespace SalonOS.Domain.Customers;

public sealed partial record CustomerContact(string? Phone, string? Email)
{
    public const string NoMatch = "none";
    public const string Existing = "existing";
    public const string Conflict = "conflict";
    public string? DisplayPhone => Trim(Phone);
    public string? DisplayEmail => Trim(Email);
    public string? NormalizedPhone => NormalizePhone(Phone);
    public string? NormalizedEmail => NormalizeEmail(Email);

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex(@"[\s().-]")]
    private static partial Regex Formatting();

    [GeneratedRegex(@"^\+?[0-9]+$")]
    private static partial Regex ValidPhone();

    public static string? NormalizePhone(string? value) =>
        Trim(value) is { } phone ? Formatting().Replace(phone, "") : null;

    public static string? NormalizeEmail(string? value) => Trim(value)?.ToLowerInvariant();

    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();
        if (DisplayPhone is null && DisplayEmail is null)
            errors["phone"] = ["customers.contact_required"];
        if (NormalizedPhone is { } phone && !ValidPhone().IsMatch(phone))
            errors["phone"] = ["customers.invalid_phone"];
        if (DisplayEmail is { } email && (!MailAddress.TryCreate(email, out var address) ||
            address.Address != email || !address.Host.Contains('.') || address.Host.EndsWith('.')))
            errors["email"] = ["customers.invalid_email"];
        return errors;
    }

    public static string Outcome(int distinctMatches) => distinctMatches switch
    {
        0 => NoMatch,
        1 => Existing,
        _ => Conflict
    };
}
