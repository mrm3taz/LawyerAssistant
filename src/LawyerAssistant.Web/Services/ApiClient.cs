using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LawyerAssistant.Contracts.Auth;
using LawyerAssistant.Contracts.Documents;

namespace LawyerAssistant.Web.Services;

/// <summary>Talks to the API, adds the login token, and turns failures into readable messages.</summary>
public class ApiClient(HttpClient http, TokenAuthStateProvider auth)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ApiResult<LoginResponse>> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, password), options: Json)
        };

        var (result, body) = await ExecuteAsync(request, handleUnauthorized: false, ct);

        if (!result.Ok)
            return new ApiResult<LoginResponse>(false, default, result.Error, result.Status);

        var value = JsonSerializer.Deserialize<LoginResponse>(body ?? "", Json);
        return new ApiResult<LoginResponse>(value is not null, value, null, result.Status);
    }

    public Task<ApiResult<T>> GetAsync<T>(string url, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Get, url, null, ct);

    public Task<ApiResult<T>> PostAsync<T>(string url, object? body, CancellationToken ct = default) =>
        SendAsync<T>(HttpMethod.Post, url, body, ct);

    public async Task<ApiResult> PostAsync(string url, object? body, CancellationToken ct = default) =>
        (await SendRawAsync(HttpMethod.Post, url, body, ct)).Result;

    public async Task<ApiResult> PutAsync(string url, object? body, CancellationToken ct = default) =>
        (await SendRawAsync(HttpMethod.Put, url, body, ct)).Result;

    public async Task<ApiResult> DeleteAsync(string url, CancellationToken ct = default) =>
        (await SendRawAsync(HttpMethod.Delete, url, null, ct)).Result;

    /// <summary>Uploads a file to a case. The real file name goes in its own field so Arabic names survive.</summary>
    public async Task<ApiResult<DocumentDto>> UploadDocumentAsync(
        Guid caseId, string? title, bool shared, string fileName, string contentType, Stream content,
        CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        if (!string.IsNullOrWhiteSpace(title))
            form.Add(new StringContent(title), "title");
        form.Add(new StringContent(shared ? "true" : "false"), "shared");
        form.Add(new StringContent(fileName), "fileName");

        var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        form.Add(file, "file", "upload.bin");

        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/cases/{caseId}/documents") { Content = form };
        var (result, text) = await ExecuteAsync(request, true, ct);

        if (!result.Ok)
            return new ApiResult<DocumentDto>(false, default, result.Error, result.Status);

        try
        {
            var value = JsonSerializer.Deserialize<DocumentDto>(text ?? "", Json);
            return new ApiResult<DocumentDto>(value is not null, value, null, result.Status);
        }
        catch (JsonException)
        {
            return new ApiResult<DocumentDto>(false, default, "Unexpected response from the server.", result.Status);
        }
    }

    /// <summary>Downloads a file as bytes.</summary>
    public async Task<ApiResult<byte[]>> GetBytesAsync(string url, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (auth.Token is { Length: > 0 } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await http.SendAsync(request, ct);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await auth.LogoutAsync();
                return new ApiResult<byte[]>(false, null, "Your session has expired. Please sign in again.", 401);
            }

            if (!response.IsSuccessStatusCode)
            {
                var text = await response.Content.ReadAsStringAsync(ct);
                return new ApiResult<byte[]>(false, null, ParseError(text, response.StatusCode), (int)response.StatusCode);
            }

            var bytes = await response.Content.ReadAsByteArrayAsync(ct);
            return new ApiResult<byte[]>(true, bytes, null, (int)response.StatusCode);
        }
        catch (HttpRequestException)
        {
            return new ApiResult<byte[]>(false, null, "Cannot reach the server. Please try again.", 0);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ApiResult<byte[]>(false, null, "The server took too long to answer.", 0);
        }
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken ct)
    {
        var (result, text) = await SendRawAsync(method, url, body, ct);
        if (!result.Ok)
            return new ApiResult<T>(false, default, result.Error, result.Status);

        try
        {
            var value = string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<T>(text, Json);
            return new ApiResult<T>(true, value, null, result.Status);
        }
        catch (JsonException)
        {
            return new ApiResult<T>(false, default, "Unexpected response from the server.", result.Status);
        }
    }

    private async Task<(ApiResult Result, string? Body)> SendRawAsync(
        HttpMethod method, string url, object? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url);

        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType(), options: Json);

        return await ExecuteAsync(request, true, ct);
    }

    private async Task<(ApiResult Result, string? Body)> ExecuteAsync(
        HttpRequestMessage request, bool handleUnauthorized, CancellationToken ct)
    {
        if (auth.Token is { Length: > 0 } token)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        try
        {
            using var response = await http.SendAsync(request, ct);
            var text = await response.Content.ReadAsStringAsync(ct);

            if (response.StatusCode == HttpStatusCode.Unauthorized && handleUnauthorized)
            {
                // Token expired or invalid: sign out, the router then shows the login page.
                await auth.LogoutAsync();
                return (new ApiResult(false, "Your session has expired. Please sign in again.", 401), null);
            }

            if (!response.IsSuccessStatusCode)
                return (new ApiResult(false, ParseError(text, response.StatusCode), (int)response.StatusCode), null);

            return (new ApiResult(true, null, (int)response.StatusCode), text);
        }
        catch (HttpRequestException)
        {
            return (new ApiResult(false, "Cannot reach the server. Please try again.", 0), null);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return (new ApiResult(false, "The server took too long to answer.", 0), null);
        }
    }

    private static string ParseError(string body, HttpStatusCode status)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                {
                    var messages = new List<string>();
                    foreach (var prop in errors.EnumerateObject())
                    {
                        if (prop.Value.ValueKind != JsonValueKind.Array) continue;
                        foreach (var item in prop.Value.EnumerateArray())
                            if (item.GetString() is { Length: > 0 } m) messages.Add(m);
                    }
                    if (messages.Count > 0) return string.Join(" ", messages);
                }

                if (root.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } t)
                    return t;

                if (root.TryGetProperty("error", out var error) && error.GetString() is { Length: > 0 } e)
                    return e;
            }
        }
        catch (JsonException)
        {
            // not JSON, fall through
        }

        return status switch
        {
            HttpStatusCode.Forbidden => "You do not have permission to do this.",
            HttpStatusCode.NotFound => "Not found.",
            _ => $"Request failed ({(int)status})."
        };
    }
}
