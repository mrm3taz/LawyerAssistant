using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Contracts.Clients;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Clients;

public class ListClientsHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<List<ClientDto>> HandleAsync(CancellationToken ct)
    {
        var clients = await db.Clients.AsNoTracking()
            .Where(c => user.IsAdmin || c.OwnerLawyerUserId == user.UserId)
            .OrderBy(c => c.FullName)
            .Select(c => new { c.Id, c.FullName, c.Email, c.Phone, c.NationalId, c.Type })
            .ToListAsync(ct);

        // Case counts only include cases this user is allowed to see.
        var counts = await db.Cases.AsNoTracking()
            .VisibleTo(user)
            .GroupBy(c => c.ClientId)
            .Select(g => new { ClientId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var countMap = counts.ToDictionary(x => x.ClientId, x => x.Count);

        return clients
            .Select(c => new ClientDto(
                c.Id, c.FullName, c.Email, c.Phone, c.NationalId, c.Type.ToString(),
                countMap.GetValueOrDefault(c.Id)))
            .ToList();
    }
}
