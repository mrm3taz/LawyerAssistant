using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Documents;

public class DeleteDocumentHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid documentId, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only staff can delete documents.");

        var doc = await db.Documents.FirstOrDefaultAsync(d => d.Id == documentId, ct)
            ?? throw new NotFoundException("Document not found.");

        await CaseAccess.GetAccessibleAsync(db, user, doc.CaseId, ct);

        db.Documents.Remove(doc);   // soft delete; the stored files are kept for the record
        await db.SaveChangesAsync(ct);
    }
}
