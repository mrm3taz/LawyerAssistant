using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

/// <summary>
/// Row-level access:
/// admins see every case;
/// a lawyer sees the cases they own plus cases another lawyer invited them to;
/// a client account sees only the cases it was added to.
/// </summary>
public static class CaseAccess
{
    public static IQueryable<Case> VisibleTo(this IQueryable<Case> query, ICurrentUser user)
    {
        if (user.IsAdmin) return query;

        var userId = user.UserId;

        if (user.IsInRole(Roles.Lawyer))
            return query.Where(c => c.ResponsibleLawyerId == userId
                                    || c.LawyerAccesses.Any(a => a.UserId == userId));

        if (user.IsInRole(Roles.Client))
            return query.Where(c => c.ClientAccesses.Any(a => a.UserId == userId));

        return query.Where(c => false);   // no role yet: nothing is visible
    }

    /// <summary>Returns the case or throws NotFound (we never reveal that a hidden case exists).</summary>
    public static async Task<Case> GetAccessibleAsync(
        IAppDbContext db, ICurrentUser user, Guid caseId, CancellationToken ct)
    {
        var found = await db.Cases.AsNoTracking().VisibleTo(user)
            .FirstOrDefaultAsync(c => c.Id == caseId, ct);
        return found ?? throw new NotFoundException("Case not found.");
    }

    /// <summary>Only the owner or an admin may invite or remove other lawyers.</summary>
    public static void EnsureOwnerOrAdmin(Case c, ICurrentUser user)
    {
        if (!user.IsAdmin && c.ResponsibleLawyerId != user.UserId)
            throw new ForbiddenException("Only the responsible lawyer or an admin can manage lawyer access.");
    }
}
