using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class DeleteCaseHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        if (!user.IsAdmin)
            throw new ForbiddenException("Only an admin can delete a case.");

        var entity = await db.Cases.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Case not found.");

        db.Cases.Remove(entity);   // becomes a soft delete in the audit interceptor
        await db.SaveChangesAsync(ct);
    }
}
