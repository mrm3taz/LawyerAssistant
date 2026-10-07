using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class DeleteCaseNoteHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid caseId, Guid noteId, CancellationToken ct)
    {
        await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);

        var note = await db.CaseNotes.FirstOrDefaultAsync(n => n.Id == noteId && n.CaseId == caseId, ct)
            ?? throw new NotFoundException("Note not found.");

        if (!user.IsAdmin && note.CreatedBy != user.UserId)
            throw new ForbiddenException("You can only delete your own notes.");

        db.CaseNotes.Remove(note);
        await db.SaveChangesAsync(ct);
    }
}
