using LawyerAssistant.Application.Cases;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Contracts.Common;

namespace LawyerAssistant.Api.Endpoints;

public static class CasesEndpoints
{
    public static void MapCases(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/cases").RequireAuthorization();

        g.MapGet("/", async (ListCasesHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(ct)));

        g.MapGet("/{id:guid}", async (Guid id, GetCaseByIdHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(id, ct)));

        g.MapPost("/", async (CreateCaseRequest req, CreateCaseHandler handler, CancellationToken ct) =>
        {
            var id = await handler.HandleAsync(req, ct);
            return Results.Created($"/api/cases/{id}", new IdResponse(id));
        });

        g.MapPut("/{id:guid}", async (Guid id, UpdateCaseRequest req, UpdateCaseHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(id, req, ct);
            return Results.NoContent();
        });

        g.MapDelete("/{id:guid}", async (Guid id, DeleteCaseHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(id, ct);
            return Results.NoContent();
        });

        g.MapPost("/{id:guid}/notes", async (Guid id, AddNoteRequest req, AddCaseNoteHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(id, req, ct)));

        g.MapDelete("/{id:guid}/notes/{noteId:guid}",
            async (Guid id, Guid noteId, DeleteCaseNoteHandler handler, CancellationToken ct) =>
            {
                await handler.HandleAsync(id, noteId, ct);
                return Results.NoContent();
            });
    }
}
