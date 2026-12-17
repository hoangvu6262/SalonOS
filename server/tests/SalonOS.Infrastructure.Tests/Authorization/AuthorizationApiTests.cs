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

    private sealed record MemberBranchProbe(Guid Id, string Name, string TimeZone);

    [PostgresFact]
    public async Task MyBranchesRespectScope()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var path = $"/api/v1/organizations/{s.OrganizationId}/my-branches";
        var result = await s.MemberClient.GetFromJsonAsync<ApiEnvelope<MemberBranchProbe[]>>(path);
        var items = result!.Data;
        Assert.Equal(2, items.Length);
        Assert.Contains(items, b => b.Id == s.BranchAId);
        Assert.Contains(items, b => b.Id == s.BranchBId);
        Assert.DoesNotContain(items, b => b.Id == s.UnassignedBranchId);
        Assert.All(items, b => Assert.False(string.IsNullOrWhiteSpace(b.TimeZone)));
        var foreign = await s.AdminClient.GetAsync($"/api/v1/organizations/{Guid.NewGuid()}/my-branches");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
    }

    private sealed record AssignmentOptionProbe(Guid MemberId, string Email, TargetBranchProbe[] Branches);
    private sealed record TargetBranchProbe(Guid Id, string Name);
    [PostgresFact]
    public async Task RoleAssignmentOptionsRespectScope()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        var path = $"/api/v1/organizations/{s.OrganizationId}/role-assignment-options";
        var active = await s.AddDirectoryMemberAsync(active: true);
        var inactive = await s.AddDirectoryMemberAsync(active: false);
        await s.GrantBranchAdministrationAsync();
        var effective = await s.MemberClient.GetFromJsonAsync<ApiEnvelope<AccessProbe>>(
            $"/api/v1/organizations/{s.OrganizationId}/access?branchId={s.BranchAId}");
        Assert.Contains(PermissionCodes.AdministrationManageAccess, effective!.Data.Permissions);
        var result = await s.AdminClient.GetFromJsonAsync<ApiEnvelope<AssignmentOptionProbe[]>>(path);
        var items = result!.Data;
        Assert.Equal(3, items.Length);
        var unassigned = Assert.Single(items, item => item.MemberId == active.MemberId);
        Assert.Equal(active.Email, unassigned.Email);
        Assert.Empty(unassigned.Branches);
        Assert.DoesNotContain(items, item => item.MemberId == inactive.MemberId);
        Assert.Contains(items, item => item.Branches.Any(branch => branch.Id == s.BranchBId));
        Assert.DoesNotContain(items.SelectMany(item => item.Branches), b => b.Id == s.UnassignedBranchId);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(path)).StatusCode);
        var foreign = await s.AdminClient.GetAsync($"/api/v1/organizations/{Guid.NewGuid()}/role-assignment-options");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
    }

    private sealed record ApiEnvelope<T>(bool Success, T Data);
    private sealed record AccessProbe(string[] EnabledFeatures, string[] Permissions);
    private sealed record FeatureProbe(string Code, bool IsEnabled, long Version);
    private sealed record ErrorEnvelope(bool Success, ErrorProbe Error);
    private sealed record ErrorProbe(string Code);
}
