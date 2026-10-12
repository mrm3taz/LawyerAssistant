using LawyerAssistant.Application.Dashboard;

namespace LawyerAssistant.Api.Endpoints;

public static class DashboardEndpoints
{
    public static void MapDashboard(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard", async (GetDashboardHandler handler, CancellationToken ct) =>
            Results.Ok(await handler.HandleAsync(ct)))
            .RequireAuthorization(Policies.AnyRole);
    }
}
