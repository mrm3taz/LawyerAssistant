using LawyerAssistant.Contracts.Cases;

namespace LawyerAssistant.Contracts.Clients;

public record ClientDto(
    Guid Id,
    string FullName,
    string? Email,
    string? Phone,
    string? NationalId,
    string Type,
    int CaseCount);

public record ClientDetailsDto(
    Guid Id,
    string FullName,
    string? Email,
    string? Phone,
    string? NationalId,
    string Type,
    List<CaseListItemDto> Cases);

public record CreateClientRequest(
    string FullName,
    string? Email = null,
    string? Phone = null,
    string? NationalId = null,
    string Type = "Individual");
