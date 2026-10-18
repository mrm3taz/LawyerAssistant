namespace LawyerAssistant.Contracts.Cases;

public record CaseNoteDto(
    Guid Id,
    string Text,
    DateTime CreatedAtUtc,
    Guid? AuthorId,
    string AuthorName,
    bool IsSharedWithClient,
    DateTime? ScheduledForUtc);

public record CaseClientUserDto(Guid UserId, string FullName, string Email);

public record CaseLawyerUserDto(Guid UserId, string FullName, string Email);

public record CaseDetailsDto(
    Guid Id,
    string CaseNumber,
    string Title,
    string? Court,
    string? CourtType,
    string? Governorate,
    string? CourtCode,
    string? Description,
    string Status,
    Guid ClientId,
    string ClientName,
    Guid ResponsibleLawyerId,
    string ResponsibleLawyerName,
    List<CaseNoteDto> Notes,
    List<CaseClientUserDto> ClientUsers,
    List<CaseLawyerUserDto> LawyerUsers,
    string? JudicialJurisdiction = null,
    string? CourtRegister = null);
