using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Contracts.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class ListCasesHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<List<CaseListItemDto>> HandleAsync(CancellationToken ct)
    {
        var rows = await db.Cases.AsNoTracking()
            .VisibleTo(user)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(CaseRow.Projection)
            .ToListAsync(ct);

        return rows.Select(r => r.ToDto()).ToList();
    }
}
