using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class RemoveCaseClientHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid caseId, Guid userId, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only staff can remove client access.");

        await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);

        var access = await db.CaseClientAccesses
            .FirstOrDefaultAsync(a => a.CaseId == caseId && a.UserId == userId, ct)
            ?? throw new NotFoundException("This client does not have access to the case.");

        db.CaseClientAccesses.Remove(access);
        await db.SaveChangesAsync(ct);
    }
}
