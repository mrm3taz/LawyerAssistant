namespace LawyerAssistant.Contracts.Cases;

public record CaseListItemDto(
    Guid Id,
    string CaseNumber,
    string Title,
    string Status,
    Guid ClientId,
    string ClientName,
    string? Court,
    string? CourtCode,
    Guid ResponsibleLawyerId,
    DateTime CreatedAtUtc,
    string ResponsibleLawyerName = "");
