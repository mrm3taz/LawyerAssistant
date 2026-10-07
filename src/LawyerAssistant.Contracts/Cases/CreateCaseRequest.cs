namespace LawyerAssistant.Contracts.Cases;

public record CreateCaseRequest(
    string CaseNumber,
    string Title,
    Guid ClientId,
    string? Court = null,
    string? Description = null,
    Guid? LawyerId = null);
