using SalonOS.Domain.Catalogs;
using Xunit;

namespace SalonOS.Application.Tests.Catalogs;

public sealed class CatalogTermsTests
{
    [Fact]
    public void TextAndFeesAreNormalized()
    {
        var payment = new PaymentMethodTerms(" Cash ", " note ", 0).Normalize();
        Assert.Equal("Cash", payment.Name);
        Assert.Equal("note", payment.Note);
        Assert.Empty(payment.Validate());
        var source = new CustomerSourceTerms("App", "", 100, 2500.125m, " vnd ").Normalize();
        Assert.Equal("VND", source.Currency);
        Assert.Empty(source.Validate());
        Assert.Empty(new CustomerSourceTerms("Walk-in", "", 0, 0, null).Validate());
        Assert.Empty(new CustomerSourceTerms("Max", "", 0, 999999999999999.9999m, "JPY").Validate());
    }

    [Fact]
    public void MissingOrOutOfRangeValuesAreRejected()
    {
        foreach (decimal? percent in new decimal?[] { null, -0.0001m, 100.0001m, 1.00001m })
            Assert.Contains("percentage", new PaymentMethodTerms("Card", "", percent).Validate().Keys);
        foreach (decimal? amount in new decimal?[] { null, -1m, 0.00001m, 1000000000000000m })
            Assert.Contains("fixedFee", new CustomerSourceTerms("App", "", 0, amount, "USD").Validate().Keys);
        foreach (var currency in new[] { null, "", "AB", "A1B", "ABCD" })
            Assert.Contains("currency", new CustomerSourceTerms("App", "", 0, 1, currency).Validate().Keys);
        Assert.Contains("currency", new CustomerSourceTerms("App", "", 0, 0, "USD").Validate().Keys);
        Assert.Contains("name", new PaymentMethodTerms(" ", "", 1).Validate().Keys);
        Assert.Equal(2, new PaymentMethodTerms(new string('n', 65), new string('x', 513), 1).Validate().Count);
    }
}
