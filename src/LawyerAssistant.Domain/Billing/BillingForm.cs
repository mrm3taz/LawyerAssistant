using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Clients;
using LawyerAssistant.Domain.Tenants;
using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Billing;

/// <summary>Case-linked form. Drafts are private; published forms are visible to authorized client accounts.</summary>
public sealed class BillingForm : AuditableEntity
{
    public Guid? CaseId { get; set; }
    public Case? Case { get; set; }
    /// <summary>Tenant lease forms have no case; they refer to a rental tenant and lessor client instead.</summary>
    public Guid? TenantId { get; set; }
    public Tenant? Tenant { get; set; }
    public Guid? LessorClientId { get; set; }
    public Client? LessorClient { get; set; }
    public Guid LawyerUserId { get; set; }
    public string Number { get; set; } = "";
    public string TemplateKey { get; set; } = "";
    public string FieldsJson { get; set; } = "{}";
    public string BrandingJson { get; set; } = "{}";
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime? EmailedAtUtc { get; set; }
}

/// <summary>Private editable letterhead profile for an individual lawyer.</summary>
public sealed class BillingProfile : AuditableEntity
{
    public Guid LawyerUserId { get; set; }
    public string SettingsJson { get; set; } = "{}";
}
