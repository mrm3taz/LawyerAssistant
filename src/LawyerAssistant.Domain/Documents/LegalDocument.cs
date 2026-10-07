using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Documents;

/// <summary>A logical document (e.g. "Power of Attorney"). Each upload becomes a new version.</summary>
public class LegalDocument : AuditableEntity
{
    public Guid CaseId { get; set; }
    public Case Case { get; set; } = default!;
    public string Title { get; set; } = default!;
    public List<DocumentVersion> Versions { get; set; } = [];
}
