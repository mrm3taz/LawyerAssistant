using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Documents;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Documents;

public class ListDocumentsHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<List<DocumentListItemDto>> HandleAsync(Guid caseId, CancellationToken ct)
    {
        await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);

        var staff = user.IsStaff();

        // Client accounts only see documents that were shared with them.
        var docs = await db.Documents.AsNoTracking()
            .Where(d => d.CaseId == caseId && (staff || d.IsSharedWithClient))
            .OrderBy(d => d.Title)
            .Select(d => new { d.Id, d.Title, d.IsSharedWithClient })
            .ToListAsync(ct);

        var ids = docs.Select(d => d.Id).ToList();

        var versions = await db.DocumentVersions.AsNoTracking()
            .Where(v => ids.Contains(v.LegalDocumentId))
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new
            {
                v.Id, v.LegalDocumentId, v.VersionNumber, v.FileName, v.SizeBytes, v.CreatedAtUtc,
                HasText = v.ExtractedText != null
            })
            .ToListAsync(ct);

        var result = new List<DocumentListItemDto>();
        foreach (var d in docs)
        {
            var mine = versions.Where(v => v.LegalDocumentId == d.Id).ToList();
            if (mine.Count == 0) continue;

            result.Add(new DocumentListItemDto(
                d.Id, caseId, d.Title, d.IsSharedWithClient, mine[0].HasText,
                mine.Select(v => new DocumentVersionDto(v.Id, v.VersionNumber, v.FileName, v.SizeBytes, v.CreatedAtUtc)).ToList()));
        }
        return result;
    }
}
