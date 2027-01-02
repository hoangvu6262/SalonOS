using Microsoft.Extensions.Configuration;
using SalonOS.Application.Gmail.ListBookings;
using SalonOS.Application.Gmail.ProcessInbox;
using SalonOS.Application.Gmail;
using SalonOS.Application.Services;
using SalonOS.Application.Availability;
using SalonOS.Application.Availability.CheckVisit;
using SalonOS.Infrastructure.Persistence.Availability;
using SalonOS.Infrastructure.Persistence.Services;
using SalonOS.Infrastructure.Gmail;
using SalonOS.Infrastructure.Persistence.Gmail;
using SalonOS.Application.Abstractions.Customers;
using SalonOS.Infrastructure.Persistence.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Abstractions.CompletedWork;
using SalonOS.Infrastructure.Persistence.CompletedWork;
using SalonOS.Application.Appointments;
using SalonOS.Infrastructure.Persistence.Appointments;
using SalonOS.Application.Abstractions.Authentication;
using SalonOS.Infrastructure.Authentication;
using SalonOS.Infrastructure.Persistence.Authentication;
using SalonOS.Application.Abstractions.Health;
using SalonOS.Application.Abstractions.Catalogs;
using SalonOS.Infrastructure.Persistence.Catalogs;
using SalonOS.Application.Abstractions.PayrollCodes;
using SalonOS.Infrastructure.Persistence.PayrollCodes;
using SalonOS.Application.Organizations.ProvisionOrganization;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Organizations;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Authorization;
using SalonOS.Infrastructure.Persistence.Authorization;
using SalonOS.Application.Abstractions.Roles;
using SalonOS.Infrastructure.Persistence.Roles;
using SalonOS.Application.Abstractions.RoleAssignments;
using SalonOS.Infrastructure.Persistence.RoleAssignments;
using SalonOS.Application.Abstractions.Features;
using SalonOS.Application.Abstractions.PermissionAudit;
using SalonOS.Infrastructure.Persistence.Features;
using SalonOS.Infrastructure.Persistence.PermissionAudit;
using SalonOS.Application.Abstractions.Employees;
using SalonOS.Infrastructure.Persistence.Employees;

namespace SalonOS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<SalonOSDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IScheduleStore, ScheduleStore>();
        services.AddScoped<IVisitReader, VisitReader>();
        services.AddScoped<VisitQuery>();
        services.AddSingleton(new AppointmentOptions());
        services.AddScoped<IWorkStore, WorkStore>();
        services.AddScoped<IAppointmentStore, AppointmentStore>();
        services.AddScoped<AppointmentScheduler>();
        services.AddScoped<IServiceStore, ServiceStore>();
        services.AddScoped<IDatabaseReadiness, DatabaseReadiness>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddScoped<ICredentialStore, CredentialStore>();
        services.AddScoped<ISessionStore, SessionStore>();
        services.AddScoped<IOrganizationProvisioningStore, OrganizationProvisioningStore>();
        services.AddScoped<IAccessSnapshotReader, AccessSnapshotReader>();
        services.AddScoped<IAccessEvaluator, AccessEvaluator>();
        services.AddScoped<IRoleAssignmentOptionsReader, RoleAssignmentOptionsReader>();
        services.AddScoped<IMyBranchesReader, MyBranchesReader>();
        services.AddScoped<AuthorizationMutationGuard>();
        services.AddScoped<IRoleQueryStore, RoleQueryStore>();
        services.AddScoped<IPaymentMethodStore, PaymentMethodStore>();
        services.AddSingleton<GmailProtection>();
        services.AddSingleton<GoogleOAuthClient>();
        services.AddSingleton<IGoogleAuthorization>(sp => sp.GetRequiredService<GoogleOAuthClient>());
        services.AddSingleton(sp => new SyncSettings(Math.Max(1,
            sp.GetRequiredService<IConfiguration>().GetValue("Gmail:ReconcileSeconds", new SyncSettings().ReconcileSeconds)),
            sp.GetRequiredService<IConfiguration>()["Gmail:Topic"]));
        services.AddScoped<ProcessInboxHandler>();
        services.AddSingleton<SalonOS.Application.Notifications.INotificationChangeFeed>(new Persistence.Notifications.PostgresNotificationChangeFeed(connectionString));
        services.AddScoped<SalonOS.Application.Notifications.NotificationAccess>();
        services.AddScoped<SalonOS.Application.Notifications.INotificationStore, Persistence.Notifications.NotificationStore>();
        services.AddScoped<SalonOS.Application.Notifications.ListNotifications.ListNotificationsHandler>();
        services.AddScoped<SalonOS.Application.Notifications.MarkRead.MarkReadHandler>();
        services.AddScoped<ISyncQueue, SyncQueue>();
        services.AddScoped<IGmailHistoryQueue, GmailHistoryQueue>();
        services.AddScoped<IMailReader, GmailReader>();
        services.AddScoped<IGmailStore, GmailStore>();
        services.AddScoped<IBookingReader, BookingReader>();
        services.AddScoped<IGmailRoutingStore, GmailRoutingStore>();
        services.AddScoped<ICustomerStore, CustomerStore>();
        services.AddScoped<ICustomerSourceStore, CustomerSourceStore>();
        services.AddScoped<IPayrollCodeStore, PayrollCodeStore>();
        services.AddScoped<IRoleMutationStore, RoleMutationStore>();
        services.AddScoped<IRoleAssignmentStore, RoleAssignmentStore>();
        services.AddScoped<IFeatureStore, FeatureStore>();
        services.AddScoped<IPermissionAuditReader, PermissionAuditReader>();
        services.AddScoped<IEmployeeStore, EmployeeStore>();
        services.AddScoped<IEmployeeInvitationStore, EmployeeInvitationStore>();
        return services;
    }
}
