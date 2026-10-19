using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Tenants;

/// <summary>A rental tenant managed by a lawyer, independent from case client records.</summary>
public sealed class Tenant : AuditableEntity
{
    public Guid LawyerUserId { get; set; }
    // Optional recurring charge, per issued bill (JOD). No automatic bill unless enabled.
    public decimal? RecurringAmountJod { get; set; }
    public int BillingEveryMonths { get; set; } = 1;
    public DateOnly? NextBillingDate { get; set; }
    public bool AutoBillingEnabled { get; set; }
    // Must be obtained explicitly before payment SMS; off by default.
    public bool SmsOptIn { get; set; }
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? NationalId { get; set; }
    public string? Address { get; set; }
    // Only an explicit one-time invitation claim grants the portal account access.
    public Guid? PortalUserId { get; set; }
    public string? InvitationHash { get; set; }
    public DateTime? InvitationExpiresAtUtc { get; set; }
}
