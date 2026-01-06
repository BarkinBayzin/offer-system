namespace OfferSystem.Api.Offers;

public static class OfferStatus
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public class Offer
{
    public Guid Id { get; set; }
    public Guid CompanyId { get; set; }
    public Guid CustomerId { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = OfferStatus.Draft;
    public decimal TotalNet { get; set; }
    public decimal TotalGross { get; set; }
    public decimal TotalDiscount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public int Version { get; set; } = 1;

    public List<OfferItem> Items { get; set; } = new();
}
