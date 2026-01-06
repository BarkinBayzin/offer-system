using System.Threading;
using System.Threading.Tasks;

namespace OfferSystem.BuildingBlocks.Messaging;

public interface IEventPublisher
{
    Task PublishAsync(string routingKey, string payloadJson, CancellationToken cancellationToken = default);
}
