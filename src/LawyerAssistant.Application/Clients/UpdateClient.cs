using FluentValidation;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Clients;
using LawyerAssistant.Domain.Clients;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Clients;

public class UpdateClientHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid id, CreateClientRequest req, CancellationToken ct)
    {
        new CreateClientValidator().ValidateAndThrow(req);

        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == id && (user.IsAdmin || c.OwnerLawyerUserId == user.UserId), ct)
            ?? throw new NotFoundException("Client not found.");

        client.FullName = req.FullName.Trim();
        client.Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim();
        client.Phone = string.IsNullOrWhiteSpace(req.Phone) ? null : req.Phone.Trim();
        client.NationalId = string.IsNullOrWhiteSpace(req.NationalId) ? null : req.NationalId.Trim();
        client.Type = Enum.Parse<ClientType>(req.Type, ignoreCase: true);

        await db.SaveChangesAsync(ct);
    }
}
