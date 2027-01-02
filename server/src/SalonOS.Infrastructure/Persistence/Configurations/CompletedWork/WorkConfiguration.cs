using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonOS.Infrastructure.Persistence.Entities.Appointments;
using SalonOS.Infrastructure.Persistence.Entities.Catalogs;
using SalonOS.Infrastructure.Persistence.Entities.CompletedWork;
using SalonOS.Infrastructure.Persistence.Entities.Employees;
using SalonOS.Infrastructure.Persistence.Entities.Organizations;

namespace SalonOS.Infrastructure.Persistence.Configurations.CompletedWork;

internal sealed class WorkConfiguration : IEntityTypeConfiguration<WorkSubmissionEntity>, IEntityTypeConfiguration<WorkPaymentEntity>
{
    public void Configure(EntityTypeBuilder<WorkSubmissionEntity> submission)
    {
        submission.HasIndex(x => new { x.OrganizationId, x.BranchId, x.RequestId }).IsUnique();
        submission.HasOne<AppointmentEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.AppointmentId }).OnDelete(DeleteBehavior.NoAction);
        submission.HasOne<EmployeeEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.EmployeeId }).OnDelete(DeleteBehavior.NoAction);
        submission.HasOne<OrganizationMemberEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.ActorMemberId }).OnDelete(DeleteBehavior.NoAction);
        submission.HasOne<CustomerSourceEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.SourceId }).OnDelete(DeleteBehavior.NoAction);
    }

    public void Configure(EntityTypeBuilder<WorkPaymentEntity> payment)
    {
        payment.HasOne<WorkSubmissionEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.BranchId, x.AppointmentId, x.Revision }).OnDelete(DeleteBehavior.NoAction);
        payment.HasOne<PaymentMethodEntity>().WithMany()
            .HasForeignKey(x => new { x.OrganizationId, x.MethodId }).OnDelete(DeleteBehavior.NoAction);
    }
}
