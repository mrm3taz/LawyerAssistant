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
        var totalClients = user.IsStaff() ? await db.Clients.CountAsync(ct) : 0;

        var recent = await visible
            .OrderByDescending(c => c.CreatedAtUtc)
            .Take(5)
            .Select(CaseRow.Projection)
            .ToListAsync(ct);

        var visibleIds = db.Cases.VisibleTo(user).Select(c => c.Id);
        var now = DateTime.UtcNow;
        var deadlines = await db.Deadlines.AsNoTracking()
            .Where(d => !d.IsCompleted && d.DueAtUtc >= now && visibleIds.Contains(d.CaseId))
            .OrderBy(d => d.DueAtUtc)
            .Take(5)
            .Select(d => new { d.Id, d.CaseId, CaseNumber = d.Case.CaseNumber, d.Title, d.DueAtUtc })
            .ToListAsync(ct);

        return new DashboardDto(
            totalClients,
            totalCases,
            activeCases,
            byStatus.Select(x => new StatusCountDto(x.Status.ToString(), x.Count)).ToList(),
            recent.Select(r => r.ToDto()).ToList(),
            deadlines.Select(d => new UpcomingDeadlineDto(d.Id, d.CaseId, d.CaseNumber, d.Title, d.DueAtUtc)).ToList());
    }
}
