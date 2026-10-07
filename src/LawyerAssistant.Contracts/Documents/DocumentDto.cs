namespace LawyerAssistant.Contracts.Documents;

public record DocumentDto(
    Guid Id,
    Guid CaseId,
    string Title,
    int VersionNumber,
    string FileName,
    long SizeBytes,
    bool CanSummarize);

public record SummaryResponse(Guid DocumentId, int VersionNumber, string Summary);
