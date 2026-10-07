using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Clients;

public class DeleteClientHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid id, CancellationToken ct)
    {
        if (!user.IsAdmin)
            throw new ForbiddenException("Only an admin can delete a client.");

        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Client not found.");

        if (await db.Cases.AnyAsync(c => c.ClientId == id, ct))
            throw new ConflictException("This client still has cases. Delete or reassign the cases first.");

        db.Clients.Remove(client);
        await db.SaveChangesAsync(ct);
    }
}
