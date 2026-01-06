using System.Text.Json;

namespace OfferSystem.BuildingBlocks.Persistence.Outbox;

public static class OutboxPayloadSerializer
{
    public static string Serialize(object integrationEvent)
    {
        return JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType());
    }
}
