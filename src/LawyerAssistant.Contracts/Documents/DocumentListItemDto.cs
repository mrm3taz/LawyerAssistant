namespace LawyerAssistant.Contracts.Documents;

public record DocumentVersionDto(Guid Id, int VersionNumber, string FileName, long SizeBytes, DateTime UploadedAtUtc);

/// <summary>Versions are sorted newest first, so Versions[0] is the current file.</summary>
public record DocumentListItemDto(
    Guid Id,
    Guid CaseId,
    string Title,
    bool SharedWithClient,
    bool CanSummarize,
    List<DocumentVersionDto> Versions);
