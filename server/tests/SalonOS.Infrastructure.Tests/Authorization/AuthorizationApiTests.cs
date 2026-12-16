using System.Net;
using System.Net.Http.Json;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Authorization;

public sealed class AuthorizationApiTests
{
    [PostgresFact]
    public async Task SameAccountHasManagerAccessInAAndStaffAccessInB()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();
        var branchA = await scenario.MemberClient.GetFromJsonAsync<ApiEnvelope<AccessProbe>>(
            $"/api/v1/organizations/{scenario.OrganizationId}/access?branchId={scenario.BranchAId}");
        var branchB = await scenario.MemberClient.GetFromJsonAsync<ApiEnvelope<AccessProbe>>(
            $"/api/v1/organizations/{scenario.OrganizationId}/access?branchId={scenario.BranchBId}");

        Assert.Contains(PermissionCodes.TimekeepingApprove, branchA!.Data.Permissions);
        Assert.DoesNotContain(PermissionCodes.TimekeepingApprove, branchB!.Data.Permissions);
        Assert.Contains(PermissionCodes.CustomersAdd, branchB.Data.Permissions);
        Assert.DoesNotContain(PermissionCodes.CustomersEdit, branchB.Data.Permissions);
    }

    [PostgresFact]
    public async Task DirectApiRequestsRespectTenantPermissionAndFeatureBoundaries()
    {
        await using var scenario = await AuthorizationScenario.CreateAsync();

        var forbidden = await scenario.MemberClient.GetAsync(
            $"/api/v1/organizations/{scenario.OrganizationId}/roles");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal("authorization.permission_denied",
            (await forbidden.Content.ReadFromJsonAsync<ErrorEnvelope>())!.Error.Code);

        var otherTenant = await scenario.MemberClient.GetAsync(
            $"/api/v1/organizations/{Guid.NewGuid()}/access?branchId={scenario.BranchAId}");
        Assert.Equal(HttpStatusCode.NotFound, otherTenant.StatusCode);
        var unassignedBranch = await scenario.MemberClient.GetAsync(
            $"/api/v1/organizations/{scenario.OrganizationId}/access?branchId={scenario.UnassignedBranchId}");
        Assert.Equal(HttpStatusCode.NotFound, unassignedBranch.StatusCode);

        var features = await scenario.AdminClient.GetFromJsonAsync<ApiEnvelope<FeatureProbe[]>>(
            $"/api/v1/organizations/{scenario.OrganizationId}/features");
        var customers = Assert.Single(features!.Data, feature => feature.Code == FeatureCodes.Customers);
        var disabled = await scenario.AdminClient.PutAsJsonAsync(
            $"/api/v1/organizations/{scenario.OrganizationId}/features/{FeatureCodes.Customers}",
            new { isEnabled = false, expectedVersion = customers.Version });
        disabled.EnsureSuccessStatusCode();

        var branchB = await scenario.MemberClient.GetFromJsonAsync<ApiEnvelope<AccessProbe>>(
            $"/api/v1/organizations/{scenario.OrganizationId}/access?branchId={scenario.BranchBId}");
        Assert.DoesNotContain(FeatureCodes.Customers, branchB!.Data.EnabledFeatures);
    }

    private sealed record ApiEnvelope<T>(bool Success, T Data);
    private sealed record AccessProbe(string[] EnabledFeatures, string[] Permissions);
    private sealed record FeatureProbe(string Code, bool IsEnabled, long Version);
    private sealed record ErrorEnvelope(bool Success, ErrorProbe Error);
    private sealed record ErrorProbe(string Code);
}
