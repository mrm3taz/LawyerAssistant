using LawyerAssistant.Application.Documents;
using Microsoft.AspNetCore.Mvc;

namespace LawyerAssistant.Api.Endpoints;

public static class DocumentsEndpoints
{
    private const long MaxFileBytes = 25 * 1024 * 1024; // 25 MB

    public static void MapDocuments(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();

        // Upload a file to a case (same title again = new version).
        api.MapPost("/cases/{caseId:guid}/documents",
            async (Guid caseId, [FromForm] string? title, IFormFile file,
                   UploadDocumentHandler handler, CancellationToken ct) =>
            {
                if (file.Length == 0)
                    return Results.BadRequest(new { error = "The file is empty." });
                if (file.Length > MaxFileBytes)
                    return Results.BadRequest(new { error = "The file is larger than 25 MB." });

                await using var stream = file.OpenReadStream();
                var dto = await handler.HandleAsync(caseId, title, file.FileName, file.ContentType, stream, ct);
                return Results.Created($"/api/documents/{dto.Id}", dto);
            })
            .DisableAntiforgery();   // JWT API, not a cookie-based form

        // AI summary of the latest version.
        api.MapPost("/documents/{id:guid}/summarize",
            async (Guid id, SummarizeDocumentHandler handler, CancellationToken ct) =>
                Results.Ok(await handler.HandleAsync(id, ct)));
    }
}
