using Microsoft.EntityFrameworkCore;
using OfferSystem.BuildingBlocks.Persistence.Outbox;
using OfferSystem.Api.Approvals;
using OfferSystem.Api.Offers;

namespace OfferSystem.Api;

public class AppDbContext : DbContext
{
    public const string OffersSchema = "offers";
    public const string ApprovalsSchema = "approvals";
    public const string BuildingBlocksSchema = "buildingblocks";

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<OfferItem> OfferItems => Set<OfferItem>();
    public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(OffersSchema);

        modelBuilder.ApplyConfiguration(new OfferConfiguration());
        modelBuilder.ApplyConfiguration(new OfferItemConfiguration());
        modelBuilder.ApplyConfiguration(new ApprovalRequestConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
