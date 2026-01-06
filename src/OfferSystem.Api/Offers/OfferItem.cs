namespace OfferSystem.Api.Offers;

public class OfferItem
{
    public Guid Id { get; set; }
    public Guid OfferId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal ListUnitPrice { get; set; }
    public decimal DiscountRate { get; set; }
    public decimal NetUnitPrice { get; set; }
    public decimal NetLineTotal { get; set; }

    public Offer Offer { get; set; } = default!;
}
