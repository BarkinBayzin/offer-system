using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OfferSystem.Api;

namespace OfferSystem.Api.Approvals;

public class ApprovalRequestConfiguration : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> builder)
    {
        builder.ToTable("approval_requests", schema: AppDbContext.ApprovalsSchema);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.State).IsRequired().HasMaxLength(50);
        builder.Property(x => x.RequiredRole).IsRequired().HasMaxLength(50);
        builder.Property(x => x.RequestedBy).IsRequired().HasMaxLength(200);
        builder.Property(x => x.DecidedBy).HasMaxLength(200);

        builder.Property(x => x.RequestedAtUtc).IsRequired();
        builder.Property(x => x.DecidedAtUtc);
    }
}
