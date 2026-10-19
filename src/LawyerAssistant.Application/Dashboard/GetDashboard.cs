using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Dashboard;
using LawyerAssistant.Domain.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Dashboard;

public class GetDashboardHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<DashboardDto> HandleAsync(CancellationToken ct)
    {
        var visible = db.Cases.AsNoTracking().VisibleTo(user);

        var byStatus = await visible
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var totalCases = byStatus.Sum(x => x.Count);
        var activeCases = byStatus
            .Where(x => x.Status is CaseStatus.Open or CaseStatus.InProgress)
            .Sum(x => x.Count);

        // The firm's client list is not shown to client accounts.
        var totalClients = user.IsStaff() ? await db.Clients.CountAsync(c => user.IsAdmin || c.OwnerLawyerUserId == user.UserId, ct) : 0;

        var recent = await visible
            .OrderByDescending(c => c.CreatedAtUtc)
            .Take(5)
            .Select(CaseRow.Projection)
            .ToListAsync(ct);

        var visibleIds = db.Cases.VisibleTo(user).Select(c => c.Id);
        var now = DateTime.UtcNow;
        var isStaff = user.IsStaff();
        var deadlineTotal = await db.Deadlines.AsNoTracking()
            .CountAsync(d => !d.IsCompleted && d.DueAtUtc >= now && visibleIds.Contains(d.CaseId), ct);
        var noteTotal = await db.CaseNotes.AsNoTracking()
            .CountAsync(n => n.ScheduledForUtc != null && n.ScheduledForUtc >= now &&
                visibleIds.Contains(n.CaseId) && (isStaff || n.IsSharedWithClient), ct);
        var deadlines = await db.Deadlines.AsNoTracking()
            .Where(d => !d.IsCompleted && d.DueAtUtc >= now && visibleIds.Contains(d.CaseId))
            .OrderBy(d => d.DueAtUtc)
            .Take(10)
            .Select(d => new UpcomingDeadlineDto(d.Id, d.CaseId, d.Case.CaseNumber, d.Title, d.DueAtUtc))
            .ToListAsync(ct);

        // A dated case note is an actionable scheduling item, not only a comment.
        // Clients may see only notes their lawyers explicitly shared.
        var scheduledNotes = await db.CaseNotes.AsNoTracking()
            .Where(n => n.ScheduledForUtc != null && n.ScheduledForUtc >= now
                && visibleIds.Contains(n.CaseId) && (isStaff || n.IsSharedWithClient))
            .OrderBy(n => n.ScheduledForUtc)
            .Take(10)
            .Select(n => new UpcomingDeadlineDto(n.Id, n.CaseId, n.Case.CaseNumber,
                n.Text, n.ScheduledForUtc!.Value))
            .ToListAsync(ct);

        var upcoming = deadlines.Concat(scheduledNotes).OrderBy(d => d.DueAtUtc).Take(5).ToList();
        return new DashboardDto(
            totalClients,
            totalCases,
            activeCases,
            deadlineTotal + noteTotal,
            byStatus.Select(x => new StatusCountDto(x.Status.ToString(), x.Count)).ToList(),
            recent.Select(r => r.ToDto()).ToList(),
            upcoming);
    }
}
