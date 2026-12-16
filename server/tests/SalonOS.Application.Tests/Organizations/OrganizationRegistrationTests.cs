using SalonOS.Domain.Organizations;
using Xunit;

namespace SalonOS.Application.Tests.Organizations;

public sealed class OrganizationRegistrationTests
{
    [Theory]
    [InlineData(" ", "Main", "Asia/Tokyo", "owner@example.com")]
    [InlineData("Salon", " ", "Asia/Tokyo", "owner@example.com")]
    [InlineData("Salon", "Main", "Unknown/City", "owner@example.com")]
    [InlineData("Salon", "Main", "Asia/Tokyo", "invalid")]
    [InlineData("Salon", "Main", "Asia/Tokyo", "Name <owner@example.com>")]
    public void RejectsInvalidRegistration(string name, string branch, string zone, string email)
    {
        Assert.Throws<ArgumentException>(() =>
            new OrganizationRegistration(Guid.NewGuid(), name, branch, zone, email));
    }

    [Fact]
    public void RequiresStableOrganizationIdentifier()
    {
        Assert.Throws<ArgumentException>(() =>
            new OrganizationRegistration(Guid.Empty, "Salon", "Main", "UTC", "owner@example.com"));
    }

    [Fact]
    public void NormalizesNamesAndAccountEmail()
    {
        var registration = new OrganizationRegistration(
            Guid.NewGuid(), " Salon ", " Main ", "Asia/Tokyo", " Owner@Example.com ");

        Assert.Equal("Salon", registration.Name);
        Assert.Equal("Main", registration.BranchName);
        Assert.Equal("owner@example.com", registration.AdministratorEmail);
    }
}
