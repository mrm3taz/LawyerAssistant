using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Scheduling;

public class CalendarEvent : AuditableEntity
{
    public string Title { get; set; } = default!;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public DateTime StartUtc { get; set; }
    public DateTime EndUtc { get; set; }
    public CalendarEventType Type { get; set; } = CalendarEventType.Other;
    public DateTime? AttendedAtUtc { get; set; }
    public Guid? AttendedByUserId { get; set; }

    public Guid? CaseId { get; set; }
    public Case? Case { get; set; }
}

public enum CalendarEventType
{
    Hearing,
    Meeting,
    Consultation,
    Other
}
