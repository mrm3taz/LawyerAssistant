using LawyerAssistant.Application.Clients;
using LawyerAssistant.Contracts.Clients;
using LawyerAssistant.Contracts.Common;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Endpoints;

public sealed record AssignClientOwnerRequest(Guid? LawyerUserId);

public static class ClientsEndpoints
{
    public static void MapClients(this IEndpointRouteBuilder app)
    {
        // The firm's client records are staff-only.
        var g = app.MapGroup("/api/clients").RequireAuthorization(Policies.Staff);

        g.MapPut("/{id:guid}/owner", async (Guid id, AssignClientOwnerRequest req,
            AppDbContext db, ICurrentUser user, CancellationToken ct) =>
        {
            if (!user.IsAdmin) return Results.Forbid();
            var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, ct);
            if (client is null) return Results.NotFound();
            if (req.LawyerUserId.HasValue && !await db.Users.AnyAsync(u => u.Id == req.LawyerUserId && u.IsActive &&
                db.UserRoles.Any(ur => ur.UserId == u.Id &&
                    db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Lawyer)), ct))
                return Results.BadRequest(new { error = "Select an active lawyer account." });
            client.OwnerLawyerUserId = req.LawyerUserId;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization(p => p.RequireRole(Roles.Admin));

        g.MapGet("/", async (ListClientsHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(ct)));

        g.MapGet("/{id:guid}", async (Guid id, GetClientByIdHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(id, ct)));

        g.MapPost("/", async (CreateClientRequest req, CreateClientHandler handler, CancellationToken ct) =>
        {
            var id = await handler.HandleAsync(req, ct);
            return Results.Created($"/api/clients/{id}", new IdResponse(id));
        });

        g.MapPut("/{id:guid}", async (Guid id, CreateClientRequest req, UpdateClientHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(id, req, ct);
            return Results.NoContent();
        });

        g.MapDelete("/{id:guid}", async (Guid id, DeleteClientHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(id, ct);
            return Results.NoContent();
        });
    }
}
