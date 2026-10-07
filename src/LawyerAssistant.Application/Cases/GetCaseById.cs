using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class GetCaseByIdHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<CaseDetailsDto> HandleAsync(Guid id, CancellationToken ct)
    {
        var c = await db.Cases.AsNoTracking()
            .VisibleTo(user)
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.CaseNumber, x.Title, x.Court, x.Description, x.Status,
                x.ClientId, ClientName = x.Client.FullName, x.ResponsibleLawyerId,
                Notes = x.Notes
                    .OrderByDescending(n => n.CreatedAtUtc)
                    .Select(n => new { n.Id, n.Text, n.CreatedAtUtc, n.CreatedBy })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Case not found.");

        return new CaseDetailsDto(
            c.Id, c.CaseNumber, c.Title, c.Court, c.Description, c.Status.ToString(),
            c.ClientId, c.ClientName, c.ResponsibleLawyerId,
            c.Notes.Select(n => new CaseNoteDto(n.Id, n.Text, n.CreatedAtUtc, n.CreatedBy)).ToList());
    }
}
