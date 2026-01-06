namespace OfferSystem.Api.Approvals;

public static class ApprovalState
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Expired = "Expired";
}

public static class ApprovalRole
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Director = "Director";
}

public class ApprovalRequest
{
    public Guid Id { get; set; }
    public Guid OfferId { get; set; }
    public string State { get; set; } = ApprovalState.Pending;
    public string RequiredRole { get; set; } = ApprovalRole.Admin;
    public string RequestedBy { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecidedBy { get; set; }
}
