namespace LawyerAssistant.Contracts.Cases;

/// <param name="CaseNumber">number/year, for example 220/2025</param>
/// <param name="CourtType">code from CourtCatalog.Types</param>
/// <param name="Governorate">code from CourtCatalog.Governorates</param>
/// <param name="CourtCode">code from CourtCatalog.Courts</param>
public record CreateCaseRequest(
    string CaseNumber,
    string Title,
    Guid ClientId,
    string CourtType,
    string Governorate,
    string CourtCode,
    string? Description = null,
    Guid? LawyerId = null,
    string? JudicialJurisdiction = null,
    string? CourtRegister = null);
