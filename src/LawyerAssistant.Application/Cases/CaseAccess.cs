using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Domain.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

/// <summary>Row-level access: admins see all cases, everyone else only their own.</summary>
public static class CaseAccess
{
    public static IQueryable<Case> VisibleTo(this IQueryable<Case> query, ICurrentUser user)
    {
        if (user.IsAdmin) return query;
        var userId = user.UserId;
        return query.Where(c => c.ResponsibleLawyerId == userId);
    }

    /// <summary>Returns the case or throws NotFound (we never reveal that a hidden case exists).</summary>
    public static async Task<Case> GetAccessibleAsync(
        IAppDbContext db, ICurrentUser user, Guid caseId, CancellationToken ct)
    {
        var found = await db.Cases.AsNoTracking().VisibleTo(user)
            .FirstOrDefaultAsync(c => c.Id == caseId, ct);
        return found ?? throw new NotFoundException("Case not found.");
    }
}
