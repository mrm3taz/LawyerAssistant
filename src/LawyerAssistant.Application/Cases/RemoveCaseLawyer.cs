using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class RemoveCaseLawyerHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid caseId, Guid userId, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only lawyers can remove lawyer access.");

        var theCase = await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);
        CaseAccess.EnsureOwnerOrAdmin(theCase, user);

        var access = await db.CaseLawyerAccesses
            .FirstOrDefaultAsync(a => a.CaseId == caseId && a.UserId == userId, ct)
            ?? throw new NotFoundException("This lawyer does not have access to the case.");

        db.CaseLawyerAccesses.Remove(access);
        await db.SaveChangesAsync(ct);
    }
}
