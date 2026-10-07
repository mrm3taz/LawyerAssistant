using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Documents;

public class DocumentVersion : BaseEntity
{
    public Guid LegalDocumentId { get; set; }
    public LegalDocument LegalDocument { get; set; } = default!;
    public int VersionNumber { get; set; }
    public string FileName { get; set; } = default!;
    public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }

    /// <summary>Relative path inside the file storage (never a user-supplied path).</summary>
    public string StoragePath { get; set; } = default!;

    /// <summary>Plain text of the file when it could be extracted (used for AI summaries).</summary>
    public string? ExtractedText { get; set; }
}
