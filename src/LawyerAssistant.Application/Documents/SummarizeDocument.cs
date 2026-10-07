using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Documents;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Documents;

public class SummarizeDocumentHandler(IAppDbContext db, IAiAssistant ai, ICurrentUser user)
{
    private const int MaxChars = 100_000;

    public async Task<SummaryResponse> HandleAsync(Guid documentId, CancellationToken ct)
    {
        var doc = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId, ct)
            ?? throw new NotFoundException("Document not found.");

        // Same case-level permission check as everything else.
        await CaseAccess.GetAccessibleAsync(db, user, doc.CaseId, ct);

        var version = await db.DocumentVersions.AsNoTracking()
            .Where(v => v.LegalDocumentId == documentId)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Document has no versions.");

        if (string.IsNullOrWhiteSpace(version.ExtractedText))
            throw new BadRequestException(
                "Only text files (.txt, .md, .csv) can be summarized for now. PDF/Word support comes later.");

        var text = version.ExtractedText.Length > MaxChars
            ? version.ExtractedText[..MaxChars]
            : version.ExtractedText;

        var summary = await ai.SummarizeAsync(text, ct);
        return new SummaryResponse(documentId, version.VersionNumber, summary);
    }
}
