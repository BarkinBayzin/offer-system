namespace OfferSystem.Api.Infrastructure.Messaging.Events;

public record OfferSubmittedIntegrationEvent(Guid OfferId, decimal TotalNet, string RequestedBy, DateTime OccurredOnUtc);

public record OfferApprovedIntegrationEvent(Guid OfferId, Guid ApprovalId, string DecidedBy, DateTime OccurredOnUtc);

public record OfferRejectedIntegrationEvent(Guid OfferId, Guid ApprovalId, string DecidedBy, DateTime OccurredOnUtc);
