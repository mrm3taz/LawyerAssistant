namespace LawyerAssistant.Contracts.Scheduling;

public record ScheduleItemDto(
    Guid Id, Guid CaseId, string CaseNumber, string CaseTitle,
    string Title, DateTime StartsAtUtc, DateTime? EndsAtUtc,
    string Kind, bool IsCompleted, string? Details);

public record CreateDeadlineRequest(Guid CaseId, string Title, DateTime DueAtUtc, int ReminderDaysBefore = 3);
public record CreateCalendarEventRequest(Guid CaseId, string Title, DateTime StartUtc, DateTime EndUtc,
    string Type = "Other", string? Description = null, string? Location = null);
public record CompleteDeadlineRequest(bool IsCompleted);
