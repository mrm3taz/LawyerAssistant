using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Documents;

public record DocumentFile(Stream Content, string FileName, string ContentType);

public class DownloadDocumentHandler(IAppDbContext db, IFileStorage storage, ICurrentUser user)
{
    public async Task<DocumentFile> HandleAsync(Guid documentId, int? versionNumber, CancellationToken ct)
    {
        var doc = await db.Documents.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentId, ct)
            ?? throw new NotFoundException("Document not found.");

        await CaseAccess.GetAccessibleAsync(db, user, doc.CaseId, ct);

        if (!user.IsStaff() && !doc.IsSharedWithClient)
            throw new NotFoundException("Document not found.");

        var versions = db.DocumentVersions.AsNoTracking().Where(v => v.LegalDocumentId == documentId);

        var version = versionNumber is { } n
            ? await versions.FirstOrDefaultAsync(v => v.VersionNumber == n, ct)
            : await versions.OrderByDescending(v => v.VersionNumber).FirstOrDefaultAsync(ct);

        if (version is null)
            throw new NotFoundException("Version not found.");

        try
        {
            var stream = await storage.OpenReadAsync(version.StoragePath, ct);
            return new DocumentFile(stream, version.FileName, version.ContentType);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new NotFoundException("The stored file could not be found.");
        }
    }
}
