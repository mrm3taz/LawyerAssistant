using LawyerAssistant.Application.Clients;
using LawyerAssistant.Contracts.Clients;
using LawyerAssistant.Contracts.Common;

namespace LawyerAssistant.Api.Endpoints;

public static class ClientsEndpoints
{
    public static void MapClients(this IEndpointRouteBuilder app)
    {
        // The firm's client records are staff-only.
        var g = app.MapGroup("/api/clients").RequireAuthorization(Policies.Staff);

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
