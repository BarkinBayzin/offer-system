namespace OfferSystem.BuildingBlocks.Persistence.Outbox;

public class OutboxMessage
{
    public Guid Id { get; set; }

    public DateTime OccurredOnUtc { get; set; }

    public string Type { get; set; } = string.Empty;

    public string PayloadJson { get; set; } = string.Empty;

    public DateTime? ProcessedOnUtc { get; set; }

    public string? Error { get; set; }
}
