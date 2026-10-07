using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Scheduling;

public class Deadline : AuditableEntity
{
    public Guid CaseId { get; set; }
    public Case Case { get; set; } = default!;
    public string Title { get; set; } = default!;
    public DateTime DueAtUtc { get; set; }
    public bool IsCompleted { get; set; }

    /// <summary>How many days before the due date the reminder fires.</summary>
    public int ReminderDaysBefore { get; set; } = 3;
    public DateTime? ReminderSentAtUtc { get; set; }
}
