using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OfferSystem.Api;

namespace OfferSystem.Api.Offers;

public class OfferItemConfiguration : IEntityTypeConfiguration<OfferItem>
{
    public void Configure(EntityTypeBuilder<OfferItem> builder)
    {
        builder.ToTable("offer_items", schema: AppDbContext.OffersSchema);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ProductCode).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Quantity).IsRequired();

        builder.Property(x => x.ListUnitPrice).HasColumnType("numeric(18,2)");
        builder.Property(x => x.DiscountRate).HasColumnType("numeric(5,4)");
        builder.Property(x => x.NetUnitPrice).HasColumnType("numeric(18,2)");
        builder.Property(x => x.NetLineTotal).HasColumnType("numeric(18,2)");
    }
}
