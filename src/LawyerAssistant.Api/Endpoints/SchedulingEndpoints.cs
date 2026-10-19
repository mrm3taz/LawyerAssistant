using LawyerAssistant.Application.Scheduling;
using LawyerAssistant.Contracts.Common;
using LawyerAssistant.Contracts.Scheduling;
using LawyerAssistant.Application.Common;

namespace LawyerAssistant.Api.Endpoints;

public static class SchedulingEndpoints
{
    public static void MapScheduling(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/scheduling").RequireAuthorization(Policies.AnyRole);
        group.MapGet("/", async (DateTime from, DateTime to, ScheduleHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.ListAsync(from.ToUniversalTime(), to.ToUniversalTime(), ct)));
        group.MapGet("/hearings/{id:guid}", async (Guid id, ScheduleHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.GetHearingAsync(id, ct))).RequireAuthorization(Policies.Staff);
        group.MapPost("/hearings/{id:guid}/attend-and-schedule", async (Guid id,
            HearingFollowUpRequest req, ScheduleHandler handler, CancellationToken ct) =>
        {
            var nextId = await handler.AttendAndScheduleAsync(id, req, ct);
            return Results.Created($"/api/scheduling/hearings/{nextId}", new IdResponse(nextId));
        }).RequireAuthorization(Policies.Staff);
        group.MapPost("/deadlines", async (CreateDeadlineRequest req, ScheduleHandler handler, CancellationToken ct) =>
        {
            var id = await handler.AddDeadlineAsync(req, ct);
            return Results.Created($"/api/scheduling/deadlines/{id}", new IdResponse(id));
        }).RequireAuthorization(Policies.Staff);
        group.MapPost("/events", async (CreateCalendarEventRequest req, ScheduleHandler handler, CancellationToken ct) =>
        {
            var id = await handler.AddEventAsync(req, ct);
            return Results.Created($"/api/scheduling/events/{id}", new IdResponse(id));
        }).RequireAuthorization(Policies.Staff);
        group.MapPut("/deadlines/{id:guid}/complete", async (Guid id, CompleteDeadlineRequest req,
            ScheduleHandler handler, CancellationToken ct) =>
        {
            await handler.CompleteDeadlineAsync(id, req.IsCompleted, ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.Staff);
        group.MapDelete("/{kind}/{id:guid}", async (string kind, Guid id, ScheduleHandler handler, CancellationToken ct) =>
        {
            await handler.DeleteAsync(kind, id, ct);
            return Results.NoContent();
        }).RequireAuthorization(Policies.Staff);
    }
}
