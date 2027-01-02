using System.Net.Http.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.Authentication.SetPassword;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Domain.Authorization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Entities.Authorization;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Authorization;

internal sealed class AuthorizationScenario : IAsyncDisposable
{
    private const string RequestHeader = "X-SalonOS-Request";
    private const string RequestMarker = "1";

    private readonly WebApplicationFactory<Program> factory;
    private readonly List<Guid> additionalAccounts = [];

    private AuthorizationScenario(
        WebApplicationFactory<Program> factory,
        HttpClient adminClient,
        HttpClient memberClient,
        Guid organizationId,
        Guid branchAId,
        Guid branchBId,
        Guid unassignedBranchId,
        Guid adminAccountId,
        Guid memberAccountId)
    {
        this.factory = factory;
        AdminClient = adminClient;
        MemberClient = memberClient;
        OrganizationId = organizationId;
        BranchAId = branchAId;
        BranchBId = branchBId;
        UnassignedBranchId = unassignedBranchId;
        AdminAccountId = adminAccountId;
        MemberAccountId = memberAccountId;
    }

    public HttpClient AdminClient { get; }
    public HttpClient MemberClient { get; }
    public Guid OrganizationId { get; }
    public Guid BranchAId { get; }
    public Guid BranchBId { get; }
    public Guid UnassignedBranchId { get; }
    public Guid AdminAccountId { get; }
    public Guid MemberAccountId { get; }

    public async Task<HttpClient> CreateSignedInClientAsync(string email, string password)
    {
        var client = CreateClient(factory);
        await SignInAsync(client, email, password);
        return client;
    }

    internal IServiceProvider Services => factory.Services;

    public static async Task<AuthorizationScenario> CreateAsync(Action<IServiceCollection>? configure = null)
    {
        var connection = PostgresFactAttribute.ConnectionString!;
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:SalonOS", connection)
                .ConfigureServices(services =>
                {
                    services.AddDataProtection().UseEphemeralDataProtectionProvider();
                    configure?.Invoke(services);
                }));
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var provision = ActivatorUtilities.CreateInstance<ProvisionOrganizationHandler>(scope.ServiceProvider);
        var passwords = ActivatorUtilities.CreateInstance<SetPasswordHandler>(scope.ServiceProvider);
        var organizationId = Guid.NewGuid();
        var adminEmail = $"admin-{Guid.NewGuid():N}@example.com";
        var memberEmail = $"member-{Guid.NewGuid():N}@example.com";
        var adminPassword = $"Admin-{Guid.NewGuid():N}";
        var memberPassword = $"Member-{Guid.NewGuid():N}";
        var provisioned = await provision.HandleAsync(new(
            organizationId, "Authorization Salon", "Branch A", "UTC", adminEmail), default);

        var memberAccountId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var branchBId = Guid.NewGuid();
        var unassignedBranchId = Guid.NewGuid();
        db.Accounts.Add(new AccountEntity(memberAccountId, memberEmail));
        db.OrganizationMembers.Add(new OrganizationMemberEntity(
            organizationId, memberId, memberAccountId, IsActive: true));
        db.Branches.AddRange(
            new BranchEntity(organizationId, branchBId, "Branch B", "UTC"),
            new BranchEntity(organizationId, unassignedBranchId, "Branch C", "UTC"));
        db.BranchMembers.AddRange(
            new BranchMemberEntity(organizationId, provisioned.BranchId, memberId),
            new BranchMemberEntity(organizationId, branchBId, memberId));
        var managerRoleId = await db.Roles.Where(role =>
                role.OrganizationId == organizationId && role.TemplateCode == RoleTemplateCodes.Manager)
            .Select(role => role.Id).SingleAsync();
        var staffRoleId = await db.Roles.Where(role =>
                role.OrganizationId == organizationId && role.TemplateCode == RoleTemplateCodes.Staff)
            .Select(role => role.Id).SingleAsync();
        db.RoleAssignments.AddRange(
            new RoleAssignmentEntity(organizationId, Guid.NewGuid(), memberId,
                managerRoleId, provisioned.BranchId, Version: 1),
            new RoleAssignmentEntity(organizationId, Guid.NewGuid(), memberId,
                staffRoleId, branchBId, Version: 1));
        await db.SaveChangesAsync();
        await passwords.HandleAsync(provisioned.AccountId, adminPassword, default);
        await passwords.HandleAsync(memberAccountId, memberPassword, default);

        var adminClient = CreateClient(factory);
        var memberClient = CreateClient(factory);
        await SignInAsync(adminClient, adminEmail, adminPassword);
        await SignInAsync(memberClient, memberEmail, memberPassword);
        return new(factory, adminClient, memberClient, organizationId,
            provisioned.BranchId, branchBId, unassignedBranchId,
            provisioned.AccountId, memberAccountId);
    }

    public async Task<(Guid MemberId, string Email)> AddDirectoryMemberAsync(bool active)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var accountId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var email = $"directory-{accountId:N}@example.com";
        db.Accounts.Add(new AccountEntity(accountId, email));
        db.OrganizationMembers.Add(new OrganizationMemberEntity(OrganizationId, memberId, accountId, active));
        await db.SaveChangesAsync();
        additionalAccounts.Add(accountId);
        return (memberId, email);
    }

    public Task GrantBranchAdministrationAsync() => GrantBranchPermissionAsync(PermissionCodes.AdministrationManageAccess);

    public async Task GrantBranchPermissionAsync(string permission)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var roleId = await db.RoleAssignments.Where(assignment => assignment.OrganizationId == OrganizationId
            && assignment.BranchId == BranchAId).Select(assignment => assignment.RoleId).SingleAsync();
        db.RolePermissions.Add(new RolePermissionEntity(OrganizationId, roleId, permission));
        await db.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        AdminClient.Dispose();
        MemberClient.Dispose();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var employeeAccountIds = await (from employee in db.Employees
                                        join member in db.OrganizationMembers
                                          on new { employee.OrganizationId, Id = employee.MemberId }
                                          equals new { member.OrganizationId, member.Id }
                                        where employee.OrganizationId == OrganizationId
                                        select member.AccountId).ToArrayAsync();
        var employeeCredentialIds = await db.AccountCredentials.Where(x => employeeAccountIds.Contains(x.AccountId))
            .Select(x => x.Id).ToArrayAsync();
        await db.LoginSessions.Where(x => employeeCredentialIds.Contains(x.CredentialId)).ExecuteDeleteAsync();
        await db.WorkPayments.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.WorkSubmissions.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.AppointmentHistory.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.AppointmentServices.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Appointments.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Set<SalonOS.Infrastructure.Persistence.Entities.Customers.CustomerEmployeeEntity>()
            .Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Customers.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Notifications.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.GmailConnections.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.EmployeeScheduleExceptions.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.EmployeeWorkingHours.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.EmployeeServices.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.BranchServices.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Services.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.OrganizationBookingSettings.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.BranchBookingSettings.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.EmployeeInvitations.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.EmployeeCompensationAssignments.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.EmployeeBranchAssignments.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Employees.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.PayrollCodeRevisions.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.PayrollCodes.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.PaymentMethods.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.CustomerSources.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.PermissionAuditEvents.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.RoleAssignments.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.RolePermissions.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Roles.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.OrganizationFeatures.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.BranchMembers.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.OrganizationMembers.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Branches.Where(x => x.OrganizationId == OrganizationId).ExecuteDeleteAsync();
        await db.Organizations.Where(x => x.Id == OrganizationId).ExecuteDeleteAsync();
        await db.AccountCredentials.Where(x =>
            x.AccountId == AdminAccountId || x.AccountId == MemberAccountId || employeeAccountIds.Contains(x.AccountId))
            .ExecuteDeleteAsync();
        await db.Accounts.Where(x => x.Id == AdminAccountId || x.Id == MemberAccountId ||
            additionalAccounts.Contains(x.Id) || employeeAccountIds.Contains(x.Id)).ExecuteDeleteAsync();
        await factory.DisposeAsync();
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient(new()
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add(RequestHeader, RequestMarker);
        return client;
    }

    private static async Task SignInAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';')[0];
        client.DefaultRequestHeaders.Add("Cookie", cookie);
    }
}
