namespace LawyerAssistant.Contracts.Cases;

public record CaseNoteDto(Guid Id, string Text, DateTime CreatedAtUtc, Guid? AuthorId);

public record CaseDetailsDto(
    Guid Id,
    string CaseNumber,
    string Title,
    string? Court,
    string? Description,
    string Status,
    Guid ClientId,
    string ClientName,
    Guid ResponsibleLawyerId,
    List<CaseNoteDto> Notes);
