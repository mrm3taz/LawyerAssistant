using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class GetCaseByIdHandler(IAppDbContext db, ICurrentUser user, IUserDirectory directory)
{
    public async Task<CaseDetailsDto> HandleAsync(Guid id, CancellationToken ct)
    {
        var staff = user.IsStaff();

        var c = await db.Cases.AsNoTracking()
            .VisibleTo(user)
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.CaseNumber, x.Title, x.Court, x.Description, x.Status,
                x.ClientId, ClientName = x.Client.FullName, x.ResponsibleLawyerId,
                // Client accounts only see notes that were shared with them.
                Notes = x.Notes
                    .Where(n => staff || n.IsSharedWithClient)
                    .OrderByDescending(n => n.CreatedAtUtc)
                    .Select(n => new { n.Id, n.Text, n.CreatedAtUtc, n.CreatedBy, n.IsSharedWithClient })
                    .ToList(),
                ClientUserIds = x.ClientAccesses.Select(a => a.UserId).ToList()
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Case not found.");

        var ids = new List<Guid> { c.ResponsibleLawyerId };
        ids.AddRange(c.Notes.Where(n => n.CreatedBy.HasValue).Select(n => n.CreatedBy!.Value));
        ids.AddRange(c.ClientUserIds);
        var people = await directory.GetUsersAsync(ids, ct);

        string NameOf(Guid? userId) =>
            userId is { } g && people.TryGetValue(g, out var p) ? p.FullName : "-";

        var clientUsers = new List<CaseClientUserDto>();
        if (staff)
        {
            foreach (var uid in c.ClientUserIds)
                if (people.TryGetValue(uid, out var p))
                    clientUsers.Add(new CaseClientUserDto(uid, p.FullName, p.Email));
        }

        return new CaseDetailsDto(
            c.Id, c.CaseNumber, c.Title, c.Court, c.Description, c.Status.ToString(),
            c.ClientId, c.ClientName, c.ResponsibleLawyerId, NameOf(c.ResponsibleLawyerId),
            c.Notes.Select(n => new CaseNoteDto(
                n.Id, n.Text, n.CreatedAtUtc, n.CreatedBy, NameOf(n.CreatedBy), n.IsSharedWithClient)).ToList(),
            clientUsers);
    }
}
