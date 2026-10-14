using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Contracts.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class ListCasesHandler(IAppDbContext db, ICurrentUser user, IUserDirectory directory)
{
    public async Task<List<CaseListItemDto>> HandleAsync(CancellationToken ct)
    {
        var rows = await db.Cases.AsNoTracking()
            .VisibleTo(user)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(CaseRow.Projection)
            .ToListAsync(ct);

        var people = await directory.GetUsersAsync(rows.Select(r => r.ResponsibleLawyerId), ct);

        return rows
            .Select(r => r.ToDto() with
            {
                ResponsibleLawyerName = people.TryGetValue(r.ResponsibleLawyerId, out var p) ? p.FullName : "-"
            })
            .ToList();
    }
}
