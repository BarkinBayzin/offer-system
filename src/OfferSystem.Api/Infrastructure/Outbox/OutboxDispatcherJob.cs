using Microsoft.EntityFrameworkCore;
using OfferSystem.BuildingBlocks.Messaging;
using OfferSystem.BuildingBlocks.Persistence.Outbox;

namespace OfferSystem.Api.Infrastructure.Outbox;

public class OutboxDispatcherJob
{
    private const int BatchSize = 50;

    private readonly AppDbContext _dbContext;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<OutboxDispatcherJob> _logger;

    public OutboxDispatcherJob(
        AppDbContext dbContext,
        IEventPublisher eventPublisher,
        ILogger<OutboxDispatcherJob> logger)
    {
        _dbContext = dbContext;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task DispatchAsync()
    {
        var pendingMessages = await _dbContext.OutboxMessages
            .Where(m => m.ProcessedOnUtc == null)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(BatchSize)
            .ToListAsync();

        if (pendingMessages.Count == 0)
        {
            return;
        }

        foreach (var message in pendingMessages)
        {
            try
            {
                await _eventPublisher.PublishAsync(message.Type, message.PayloadJson);
                message.ProcessedOnUtc = DateTime.UtcNow;
                message.Error = null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to dispatch outbox message {MessageId}", message.Id);
                message.Error = ex.Message[..Math.Min(ex.Message.Length, 1000)];
            }
        }

        await _dbContext.SaveChangesAsync();
    }
}
