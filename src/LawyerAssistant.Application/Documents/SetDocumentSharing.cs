using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Documents;

public class SetDocumentSharingHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid documentId, bool shared, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only staff can change sharing.");

        var doc = await db.Documents.FirstOrDefaultAsync(d => d.Id == documentId, ct)
            ?? throw new NotFoundException("Document not found.");

        await CaseAccess.GetAccessibleAsync(db, user, doc.CaseId, ct);

        doc.IsSharedWithClient = shared;
        await db.SaveChangesAsync(ct);
    }
}
