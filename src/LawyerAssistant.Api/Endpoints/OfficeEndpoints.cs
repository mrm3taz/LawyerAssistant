using System.Text.Json;
using LawyerAssistant.Api.Office;
using LawyerAssistant.Application.Documents;
using LawyerAssistant.Contracts.Documents;

namespace LawyerAssistant.Api.Endpoints;

public static class OfficeEndpoints
{
    // WOPI property names are case-sensitive. Do not apply ASP.NET's camelCase defaults.
    private static readonly JsonSerializerOptions WopiJsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = null
    };

    public static void MapOffice(this IEndpointRouteBuilder app)
    {
        var authorized = app.MapGroup("/api").RequireAuthorization(Policies.Staff);
        authorized.MapGet("/documents/{id:guid}/office", async (Guid id, OfficeService svc, CancellationToken ct) =>
            Results.Ok(await svc.SessionAsync(id, ct)));
        authorized.MapPost("/cases/{caseId:guid}/documents/new", async (Guid caseId,
            NewOfficeDocumentRequest req, OfficeService svc, UploadDocumentHandler uploader, CancellationToken ct) =>
            Results.Ok(await svc.CreateAsync(caseId, req, uploader, ct)));

        // WOPI is accessed by the Collabora service, not with the browser's JWT.
        // The signed, document-scoped access_token is still checked on every request.
        var wopi = app.MapGroup("/wopi/files").AllowAnonymous();
        wopi.MapGet("/{id:guid}", async (Guid id, string? access_token, OfficeService svc, CancellationToken ct) =>
        {
            if (string.IsNullOrEmpty(access_token)) return Results.Unauthorized();
            return Results.Json(await svc.FileInfoAsync(id, access_token, ct), WopiJsonOptions);
        });
        wopi.MapGet("/{id:guid}/contents", async (Guid id, string? access_token, OfficeService svc, CancellationToken ct) =>
        {
            if (string.IsNullOrEmpty(access_token)) return Results.Unauthorized();
            var file = await svc.FileAsync(id, access_token, ct);
            return Results.Stream(file.Data, file.ContentType);
        });
        wopi.MapPost("/{id:guid}/contents", async (Guid id, string? access_token, HttpRequest request,
            HttpResponse response, OfficeService svc, OfficeLocks locks, CancellationToken ct) =>
        {
            if (string.IsNullOrEmpty(access_token)) return Results.Unauthorized();
            // Do not allow an unlocked or mismatched WOPI save.
            var current = locks.Current(id);
            var supplied = request.Headers["X-WOPI-Lock"].ToString();
            if (current is null || current != supplied)
            {
                response.Headers["X-WOPI-Lock"] = current ?? "";
                return Results.StatusCode(StatusCodes.Status409Conflict);
            }
            await svc.SaveAsync(id, access_token, request.Body, ct);
            return Results.Ok();
        }).DisableAntiforgery();

        wopi.MapPost("/{id:guid}", async (Guid id, string? access_token, HttpRequest request,
            HttpResponse response, OfficeService svc, OfficeLocks locks, CancellationToken ct) =>
        {
            if (string.IsNullOrEmpty(access_token)) return Results.Unauthorized();
            // Validate the token, its user, and current case permission on every lock operation.
            await svc.FileInfoAsync(id, access_token, ct);
            var operation = request.Headers["X-WOPI-Override"].ToString().ToUpperInvariant();
            var key = request.Headers["X-WOPI-Lock"].ToString();
            var result = operation switch
            {
                "LOCK" => locks.Lock(id, key),
                "REFRESH_LOCK" => locks.Lock(id, key, refresh: true),
                "UNLOCK" => locks.Unlock(id, key),
                "GET_LOCK" => true,
                _ => false
            };
            if (operation == "GET_LOCK" || !result)
                response.Headers["X-WOPI-Lock"] = locks.Current(id) ?? "";
            return result ? Results.Ok() : Results.StatusCode(StatusCodes.Status409Conflict);
        }).DisableAntiforgery();
    }
}
