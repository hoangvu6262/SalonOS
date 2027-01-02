using SalonOS.Infrastructure.Persistence.Entities.Appointments;
using SalonOS.Infrastructure.Persistence.Entities.CompletedWork;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;
using SalonOS.Infrastructure.Persistence.Entities.Customers;
using Microsoft.EntityFrameworkCore;
using SalonOS.Infrastructure.Persistence.Entities.Services;
using SalonOS.Infrastructure.Persistence.Entities.Availability;
using SalonOS.Infrastructure.Persistence.Entities.Catalogs;
using SalonOS.Infrastructure.Persistence.Entities.Authentication;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;
using SalonOS.Infrastructure.Persistence.Entities.Authorization;
using SalonOS.Infrastructure.Persistence.Entities.PayrollCodes;
using SalonOS.Infrastructure.Persistence.Entities.Employees;

namespace SalonOS.Infrastructure.Persistence;

public sealed class SalonOSDbContext(DbContextOptions<SalonOSDbContext> options) : DbContext(options)
{
    public DbSet<WorkSubmissionEntity> WorkSubmissions => Set<WorkSubmissionEntity>();
    public DbSet<WorkPaymentEntity> WorkPayments => Set<WorkPaymentEntity>();
    public DbSet<OrganizationEntity> Organizations => Set<OrganizationEntity>();
    public DbSet<AccountEntity> Accounts => Set<AccountEntity>();
    public DbSet<AccountCredentialEntity> AccountCredentials => Set<AccountCredentialEntity>();
    public DbSet<LoginSessionEntity> LoginSessions => Set<LoginSessionEntity>();
    public DbSet<BranchEntity> Branches => Set<BranchEntity>();
    public DbSet<OrganizationMemberEntity> OrganizationMembers => Set<OrganizationMemberEntity>();
    public DbSet<BranchMemberEntity> BranchMembers => Set<BranchMemberEntity>();
    public DbSet<FeatureEntity> Features => Set<FeatureEntity>();
    public DbSet<PermissionEntity> Permissions => Set<PermissionEntity>();
    public DbSet<OrganizationFeatureEntity> OrganizationFeatures => Set<OrganizationFeatureEntity>();
    public DbSet<RoleEntity> Roles => Set<RoleEntity>();
    public DbSet<RolePermissionEntity> RolePermissions => Set<RolePermissionEntity>();
    public DbSet<RoleAssignmentEntity> RoleAssignments => Set<RoleAssignmentEntity>();
    public DbSet<PermissionAuditEventEntity> PermissionAuditEvents => Set<PermissionAuditEventEntity>();

    public DbSet<PayrollCodeEntity> PayrollCodes => Set<PayrollCodeEntity>();
    public DbSet<PaymentMethodEntity> PaymentMethods => Set<PaymentMethodEntity>();
    public DbSet<Entities.Notifications.NotificationEntity> Notifications => Set<Entities.Notifications.NotificationEntity>();
    public DbSet<Entities.Notifications.NotificationRecipientEntity> NotificationRecipients => Set<Entities.Notifications.NotificationRecipientEntity>();
    public DbSet<ServiceEntity> Services => Set<ServiceEntity>();
    public DbSet<BranchServiceEntity> BranchServices => Set<BranchServiceEntity>();
    public DbSet<EmployeeServiceEntity> EmployeeServices => Set<EmployeeServiceEntity>();
    public DbSet<OrganizationBookingSettingsEntity> OrganizationBookingSettings => Set<OrganizationBookingSettingsEntity>();
    public DbSet<BranchBookingSettingsEntity> BranchBookingSettings => Set<BranchBookingSettingsEntity>();
    public DbSet<EmployeeWorkingHoursEntity> EmployeeWorkingHours => Set<EmployeeWorkingHoursEntity>();
    public DbSet<EmployeeScheduleExceptionEntity> EmployeeScheduleExceptions => Set<EmployeeScheduleExceptionEntity>();
    public DbSet<EmployeeScheduleExceptionPeriodEntity> EmployeeScheduleExceptionPeriods => Set<EmployeeScheduleExceptionPeriodEntity>();
    public DbSet<AppointmentEntity> Appointments => Set<AppointmentEntity>();
    public DbSet<AppointmentServiceEntity> AppointmentServices => Set<AppointmentServiceEntity>();
    public DbSet<AppointmentHistoryEntity> AppointmentHistory => Set<AppointmentHistoryEntity>();
    public DbSet<GmailServiceMapping> GmailServiceMappings => Set<GmailServiceMapping>();
    public DbSet<GmailServiceMappingItem> GmailServiceMappingItems => Set<GmailServiceMappingItem>();
    public DbSet<GmailConnection> GmailConnections => Set<GmailConnection>();
    public DbSet<GmailBookingSource> GmailBookingSources => Set<GmailBookingSource>();
    public DbSet<GmailBranchMapping> GmailBranchMappings => Set<GmailBranchMapping>();
    public DbSet<GmailStaffAlias> GmailStaffAliases => Set<GmailStaffAlias>();
    public DbSet<GmailCredential> GmailCredentials => Set<GmailCredential>();
    public DbSet<GmailRun> GmailRuns => Set<GmailRun>();
    public DbSet<GmailMessage> GmailMessages => Set<GmailMessage>();
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();
    public DbSet<CustomerSourceEntity> CustomerSources => Set<CustomerSourceEntity>();
    public DbSet<PayrollRateRevisionEntity> PayrollCodeRevisions => Set<PayrollRateRevisionEntity>();
    public DbSet<OrganizationEmployeeCounterEntity> OrganizationEmployeeCounters => Set<OrganizationEmployeeCounterEntity>();
    public DbSet<EmployeeEntity> Employees => Set<EmployeeEntity>();
    public DbSet<EmployeeBranchAssignmentEntity> EmployeeBranchAssignments => Set<EmployeeBranchAssignmentEntity>();
    public DbSet<EmployeeCompensationEntity> EmployeeCompensationAssignments => Set<EmployeeCompensationEntity>();
    public DbSet<EmployeeInvitationEntity> EmployeeInvitations => Set<EmployeeInvitationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SalonOSDbContext).Assembly);
}
