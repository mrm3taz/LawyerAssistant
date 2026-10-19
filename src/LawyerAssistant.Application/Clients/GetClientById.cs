using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Clients;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Clients;

public class GetClientByIdHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<ClientDetailsDto> HandleAsync(Guid id, CancellationToken ct)
    {
        var c = await db.Clients.AsNoTracking()
            .Where(x => x.Id == id && (user.IsAdmin || x.OwnerLawyerUserId == user.UserId))
            .Select(x => new { x.Id, x.FullName, x.Email, x.Phone, x.NationalId, x.Type })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("Client not found.");

        var cases = await db.Cases.AsNoTracking()
            .VisibleTo(user)
            .Where(x => x.ClientId == id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(CaseRow.Projection)
            .ToListAsync(ct);

        return new ClientDetailsDto(
            c.Id, c.FullName, c.Email, c.Phone, c.NationalId, c.Type.ToString(),
            cases.Select(r => r.ToDto()).ToList());
    }
}
