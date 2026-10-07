using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Cases;

public class CaseNote : AuditableEntity
{
    public Guid CaseId { get; set; }
    public Case Case { get; set; } = default!;
    public string Text { get; set; } = default!;
}
