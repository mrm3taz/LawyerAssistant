using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class SetNoteSharingHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid caseId, Guid noteId, bool shared, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only staff can change sharing.");

        await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);

        var note = await db.CaseNotes.FirstOrDefaultAsync(n => n.Id == noteId && n.CaseId == caseId, ct)
            ?? throw new NotFoundException("Note not found.");

        note.IsSharedWithClient = shared;
        await db.SaveChangesAsync(ct);
    }
}
