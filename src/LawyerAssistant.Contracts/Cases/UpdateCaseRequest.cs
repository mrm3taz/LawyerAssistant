namespace LawyerAssistant.Contracts.Cases;

public record UpdateCaseRequest(
    string Title,
    string? Court,
    string? Description,
    string Status,
    Guid? LawyerId = null);

public record AddNoteRequest(string Text, bool ShareWithClient = false);

public record AddCaseClientRequest(string Email);
