using SalonOS.Domain.Gmail;
using Xunit;

namespace SalonOS.Application.Tests.Gmail;

public class BookingRoutingTests
{
    [Theory]
    [InlineData(null, "Ａ店", true)]
    [InlineData("001", "A店", true)]
    [InlineData("1", "A店", false)]
    [InlineData("001", "B店", false)]
    public void ChecksAllEvidence(string? store, string salon, bool resolves)
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var item = new BookingCandidate(MessageState.Parsed, "TEST-1", new DateTime(2027, 1, 5, 13, 0, 0),
            90, "Test", NoPreference: true, StoreId: store, SalonName: salon);
        var result = BookingRouting.Resolve(item, null,
            [new(a, "001", "A店", null), new(b, "002", "B店", null)], []);
        Assert.Equal(resolves ? a : (Guid?)null, result.BranchId);
        Assert.Equal(resolves, result.Reason is null);
        Assert.Null(result.EmployeeId);
    }

    [Fact]
    public void AddressAndDedicatedBindingMustAgreeWithStore()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        BranchRule[] rules = [new(a, "001", null, "East"), new(b, "002", null, "West")];
        var item = new BookingCandidate(MessageState.Parsed, StoreId: "001", NoPreference: true);
        Assert.Null(BookingRouting.Resolve(item, b, rules, []).BranchId);
        Assert.Null(BookingRouting.Resolve(item with { Address = "West" }, null, rules, []).BranchId);
        Assert.Equal(a, BookingRouting.Resolve(item with { StoreId = null, Address = " East " }, null, rules, []).BranchId);
    }

    [Fact]
    public void RequiresUniqueEligibleEmployeeAndBranch()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var person = Guid.NewGuid();
        var named = new BookingCandidate(MessageState.Parsed, Employee: "Ａ");
        StaffMatch first = new(person, a, "A");
        StaffMatch second = new(person, b, "A");
        Assert.Null(BookingRouting.Resolve(named, null, [], [first, second]).BranchId);
        Assert.Equal(person, BookingRouting.Resolve(named, a, [], [first, second]).EmployeeId);
        Assert.Null(BookingRouting.Resolve(named, a, [], [first, new(Guid.NewGuid(), a, "A")]).EmployeeId);
        Assert.NotNull(BookingRouting.Resolve(named, b, [], [first]).Reason);
        Assert.NotNull(BookingRouting.Resolve(named with { Employee = null }, a, [], []).Reason);
        Assert.Null(BookingRouting.Resolve(named with { SalonName = "B店" }, a,
            [new(a, null, "A店", null)], [first]).BranchId);
    }
}
