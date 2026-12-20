using System.Text.Json.Serialization;
using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Domain.Catalogs;

namespace SalonOS.Api.Contracts.Catalogs;

public sealed record CatalogVersionRequestDto(long ExpectedVersion);

public sealed record PaymentMethodRequestDto(
    string? Name, string? Note,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal? Percentage,
    long ExpectedVersion = 0)
{
    internal PaymentMethodTerms Terms() => new(Name ?? string.Empty, Note ?? string.Empty, Percentage);
}

public sealed record PaymentMethodResponseDto(
    Guid Id, string Name, string Note,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal Percentage,
    bool IsActive, long Version)
{
    internal static PaymentMethodResponseDto From(PaymentMethodView row) =>
        new(row.Id, row.Name, row.Note, row.Percentage, row.IsActive, row.Version);
}

public sealed record CustomerSourceRequestDto(
    string? Name, string? Note,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal? Percentage,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] decimal? FixedFee,
    string? Currency,
    long ExpectedVersion = 0)
{
    internal CustomerSourceTerms Terms() => new(Name ?? string.Empty, Note ?? string.Empty, Percentage, FixedFee, Currency);
}

public sealed record CustomerSourceResponseDto(
    Guid Id, string Name, string Note,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal Percentage,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString)] decimal FixedFee,
    string? Currency,
    bool IsActive, long Version)
{
    internal static CustomerSourceResponseDto From(CustomerSourceView row) =>
        new(row.Id, row.Name, row.Note, row.Percentage, row.FixedFee, row.Currency, row.IsActive, row.Version);
}
