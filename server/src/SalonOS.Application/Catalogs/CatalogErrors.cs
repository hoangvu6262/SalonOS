using SalonOS.Application.Common;

namespace SalonOS.Application.Catalogs;

public static class CatalogErrors
{
    private const string DuplicateCode = "catalogs.duplicate_name";
    public static readonly ApplicationError DuplicateName = new(DuplicateCode, "Name already in use.",
        ErrorKind.Conflict, new Dictionary<string, string[]> { ["name"] = [DuplicateCode] });
    public static readonly ApplicationError StaleVersion = new(
        "catalogs.stale_version", "The catalog entry has changed.", ErrorKind.Conflict);
    public static readonly ApplicationError InvalidState = new(
        "catalogs.invalid_state", "The entry is already in that state.", ErrorKind.Conflict);
    public static readonly ApplicationError NotFound = new(
        "catalogs.not_found", "Catalog entry not found.", ErrorKind.NotFound);
    public static ApplicationError Validation(Dictionary<string, string[]> fields) =>
        new("catalogs.validation", "Invalid catalog entry.", ErrorKind.Validation, fields);
}
