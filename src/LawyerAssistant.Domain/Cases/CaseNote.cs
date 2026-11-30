using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Cases;

public class CaseNote : AuditableEntity
{
    public Guid CaseId { get; set; }
    public Case Case { get; set; } = default!;
    public string Text { get; set; } = default!;
    /// <summary>Optional case-task date, shown in the dashboard and scheduling calendar.</summary>
    public DateTime? ScheduledForUtc { get; set; }

    /// <summary>Internal by default. Only shared notes are visible to client accounts.</summary>
    public bool IsSharedWithClient { get; set; }
}
