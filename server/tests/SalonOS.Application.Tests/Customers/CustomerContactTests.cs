using SalonOS.Domain.Customers;
using Xunit;

namespace SalonOS.Application.Tests.Customers;

public sealed class CustomerContactTests
{
    [Fact]
    public void ContactsKeepPrefixesAndTags()
    {
        Assert.Equal("+090123", CustomerContact.NormalizePhone(" +090 (1)-2.3 "));
        Assert.Equal("090123", CustomerContact.NormalizePhone("090-123"));
        Assert.Equal("a+b@example.org", CustomerContact.NormalizeEmail(" A+B@Example.Org "));
        Assert.Equal("none", CustomerContact.Outcome(0));
        Assert.Equal("existing", CustomerContact.Outcome(1));
        Assert.Equal("conflict", CustomerContact.Outcome(2));
    }

    [Theory]
    [InlineData(null, " ")]
    [InlineData("+", null)]
    [InlineData("1+23", "a@example.org")]
    [InlineData("abc", null)]
    [InlineData("123", "invalid")]
    [InlineData(null, "Name <a@example.org>")]
    public void RejectsMissingOrMalformedContact(string? phone, string? email) =>
        Assert.NotEmpty(new CustomerContact(phone, email).Validate());
}
