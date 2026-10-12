using LawyerAssistant.Application.Documents;
using LawyerAssistant.Contracts.Common;
using Microsoft.AspNetCore.Mvc;

namespace LawyerAssistant.Api.Endpoints;

public static class DocumentsEndpoints
{
    private const long MaxFileBytes = 25 * 1024 * 1024; // 25 MB

    public static void MapDocuments(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization(Policies.AnyRole);

        // List the documents of a case (client accounts only get the shared ones).
        api.MapGet("/cases/{caseId:guid}/documents",
            async (Guid caseId, ListDocumentsHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(caseId, ct)));

        // Download a file (latest version, or ?version=N).
        api.MapGet("/documents/{id:guid}/download",
            async (Guid id, int? version, DownloadDocumentHandler handler, CancellationToken ct) =>
            {
                var file = await handler.HandleAsync(id, version, ct);
                return Results.File(file.Content, file.ContentType, file.FileName);
            });

        // Upload (same title again = new version). The real file name travels in its own field
        // so Arabic names survive the upload.
        api.MapPost("/cases/{caseId:guid}/documents",
            async (Guid caseId, [FromForm] string? title, [FromForm] bool? shared, [FromForm] string? fileName,
                   IFormFile file, UploadDocumentHandler handler, CancellationToken ct) =>
            {
                if (file.Length == 0)
                    return Results.BadRequest(new { error = "The file is empty." });
                if (file.Length > MaxFileBytes)
                    return Results.BadRequest(new { error = "The file is larger than 25 MB." });

                var name = string.IsNullOrWhiteSpace(fileName) ? file.FileName : fileName;

                await using var stream = file.OpenReadStream();
                var dto = await handler.HandleAsync(
                    caseId, title, shared ?? false, name, file.ContentType, stream, ct);
                return Results.Created($"/api/documents/{dto.Id}", dto);
            })
            .DisableAntiforgery()   // JWT API, not a cookie-based form
            .RequireAuthorization(Policies.Staff);

        api.MapPut("/documents/{id:guid}/sharing",
            async (Guid id, SetSharingRequest req, SetDocumentSharingHandler handler, CancellationToken ct) =>
            {
                await handler.HandleAsync(id, req.Shared, ct);
                return Results.NoContent();
            }).RequireAuthorization(Policies.Staff);

        api.MapDelete("/documents/{id:guid}",
            async (Guid id, DeleteDocumentHandler handler, CancellationToken ct) =>
            {
                await handler.HandleAsync(id, ct);
                return Results.NoContent();
            }).RequireAuthorization(Policies.Staff);

        // AI summary of the latest version.
        api.MapPost("/documents/{id:guid}/summarize",
            async (Guid id, SummarizeDocumentHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(id, ct)))
            .RequireAuthorization(Policies.Staff);
    }
}
