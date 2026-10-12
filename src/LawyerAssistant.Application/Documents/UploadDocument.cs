using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Documents;
using LawyerAssistant.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Documents;

public class UploadDocumentHandler(IAppDbContext db, IFileStorage storage, ICurrentUser user)
{
    // Text can be read directly. PDF/Word text extraction is a later addition.
    private static readonly HashSet<string> TextExtensions = [".txt", ".md", ".csv"];

    public async Task<DocumentDto> HandleAsync(
        Guid caseId, string? title, bool sharedWithClient, string fileName, string contentType,
        Stream content, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only staff can upload documents.");

        await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);

        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName))
            throw new BadRequestException("File name is required.");

        var docTitle = string.IsNullOrWhiteSpace(title)
            ? Path.GetFileNameWithoutExtension(safeName)
            : title.Trim();

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        string? text = null;
        if (TextExtensions.Contains(Path.GetExtension(safeName).ToLowerInvariant()))
        {
            using var reader = new StreamReader(buffer, leaveOpen: true);
            text = await reader.ReadToEndAsync(ct);
            buffer.Position = 0;
        }

        var storagePath = await storage.SaveAsync(buffer, safeName, ct);

        // Same title in the same case = new version of the existing document.
        var doc = await db.Documents.FirstOrDefaultAsync(d => d.CaseId == caseId && d.Title == docTitle, ct);
        if (doc is null)
        {
            doc = new LegalDocument { CaseId = caseId, Title = docTitle, IsSharedWithClient = sharedWithClient };
            db.Documents.Add(doc);
        }

        var lastVersion = await db.DocumentVersions
            .Where(v => v.LegalDocumentId == doc.Id)
            .MaxAsync(v => (int?)v.VersionNumber, ct) ?? 0;

        var version = new DocumentVersion
        {
            LegalDocumentId = doc.Id,
            VersionNumber = lastVersion + 1,
            FileName = safeName,
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            SizeBytes = buffer.Length,
            StoragePath = storagePath,
            ExtractedText = text
        };
        db.DocumentVersions.Add(version);

        await db.SaveChangesAsync(ct);

        return new DocumentDto(doc.Id, caseId, doc.Title, version.VersionNumber,
            version.FileName, version.SizeBytes, CanSummarize: text is not null);
    }
}
