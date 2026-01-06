using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OfferSystem.Api;

namespace OfferSystem.Api.Offers;

public class OfferConfiguration : IEntityTypeConfiguration<Offer>
{
    public void Configure(EntityTypeBuilder<Offer> builder)
    {
        builder.ToTable("offers", schema: AppDbContext.OffersSchema);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Currency).IsRequired().HasMaxLength(3);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(50);

        builder.Property(x => x.TotalNet).HasColumnType("numeric(18,2)");
        builder.Property(x => x.TotalGross).HasColumnType("numeric(18,2)");
        builder.Property(x => x.TotalDiscount).HasColumnType("numeric(18,2)");

        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).IsRequired();

        builder.Property(x => x.Version)
            .HasDefaultValue(1);

        builder.HasMany(x => x.Items)
            .WithOne(x => x.Offer)
            .HasForeignKey(x => x.OfferId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
