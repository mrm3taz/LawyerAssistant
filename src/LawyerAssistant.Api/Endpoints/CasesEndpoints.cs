using LawyerAssistant.Application.Cases;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Contracts.Common;

namespace LawyerAssistant.Api.Endpoints;

public static class CasesEndpoints
{
    public static void MapCases(this IEndpointRouteBuilder app)
    {
        // Everyone with a role can read (the data is already filtered per user).
        var g = app.MapGroup("/api/cases").RequireAuthorization(Policies.AnyRole);

        g.MapGet("/", async (ListCasesHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(ct)));

        g.MapGet("/{id:guid}", async (Guid id, GetCaseByIdHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(id, ct)));

        // Everything below changes data: staff only.
        g.MapPost("/", async (CreateCaseRequest req, CreateCaseHandler handler, CancellationToken ct) =>
        {
            var id = await handler.HandleAsync(req, ct);
            return Results.Created($"/api/cases/{id}", new IdResponse(id));
        }).RequireAuthorization(Policies.Staff);

        g.MapPut("/{id:guid}", async (Guid id, UpdateCaseRequest req, UpdateCaseHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(id, req, ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.Staff);

        g.MapDelete("/{id:guid}", async (Guid id, DeleteCaseHandler handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(id, ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.Staff);

        // Notes
        g.MapPost("/{id:guid}/notes", async (Guid id, AddNoteRequest req, AddCaseNoteHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(id, req, ct)))
            .RequireAuthorization(Policies.Staff);

        g.MapDelete("/{id:guid}/notes/{noteId:guid}",
            async (Guid id, Guid noteId, DeleteCaseNoteHandler handler, CancellationToken ct) =>
            {
                await handler.HandleAsync(id, noteId, ct);
                return Results.NoContent();
            }).RequireAuthorization(Policies.Staff);

        g.MapPut("/{id:guid}/notes/{noteId:guid}/sharing",
            async (Guid id, Guid noteId, SetSharingRequest req, SetNoteSharingHandler handler, CancellationToken ct) =>
            {
                await handler.HandleAsync(id, noteId, req.Shared, ct);
                return Results.NoContent();
            }).RequireAuthorization(Policies.Staff);

        // Client accounts linked to the case
        g.MapPost("/{id:guid}/clients",
            async (Guid id, AddCaseClientRequest req, AddCaseClientHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(id, req, ct)))
            .RequireAuthorization(Policies.Staff);

        g.MapDelete("/{id:guid}/clients/{userId:guid}",
            async (Guid id, Guid userId, RemoveCaseClientHandler handler, CancellationToken ct) =>
            {
                await handler.HandleAsync(id, userId, ct);
                return Results.NoContent();
            }).RequireAuthorization(Policies.Staff);

        // Other lawyers invited to the case (owner or admin only)
        g.MapPost("/{id:guid}/lawyers",
            async (Guid id, AddCaseLawyerRequest req, AddCaseLawyerHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(id, req, ct)))
            .RequireAuthorization(Policies.Staff);

        g.MapDelete("/{id:guid}/lawyers/{userId:guid}",
            async (Guid id, Guid userId, RemoveCaseLawyerHandler handler, CancellationToken ct) =>
            {
                await handler.HandleAsync(id, userId, ct);
                return Results.NoContent();
            }).RequireAuthorization(Policies.Staff);
    }
}
