namespace LawyerAssistant.Contracts.Cases;

/// <summary>Court fields are optional on update. Leave them empty to keep the current court.</summary>
public record UpdateCaseRequest(
    string Title,
    string? Description,
    string Status,
    string? CourtType = null,
    string? Governorate = null,
    string? CourtCode = null,
    Guid? LawyerId = null,
    string? JudicialJurisdiction = null,
    string? CourtRegister = null);

public record AddNoteRequest(string Text, bool ShareWithClient = false, DateTime? ScheduledForUtc = null);

public record AddCaseClientRequest(string Email);

public record AddCaseLawyerRequest(string Email);
