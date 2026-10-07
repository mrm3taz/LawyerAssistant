using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using Microsoft.Extensions.Options;

namespace LawyerAssistant.Infrastructure.Ai;

public class AnthropicOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "claude-sonnet-5-5";
    public int MaxTokens { get; set; } = 2000;
}

public class ClaudeAssistant(HttpClient http, IOptions<AnthropicOptions> options) : IAiAssistant
{
    private const string SystemPrompt =
        "You are an assistant for a practicing lawyer. Work only from the text you are given. " +
        "Never invent facts, citations, dates or case law. If something is not in the text, say so. " +
        "Your output is a draft for the lawyer to review, not legal advice to a client. " +
        "Be concise and structured.";

    public Task<string> SummarizeAsync(string documentText, CancellationToken ct = default) =>
        SendAsync(
            "Summarize the following legal document for a lawyer. Cover: the parties, key dates and deadlines, " +
            "main obligations, risks or unusual clauses, and open questions.\n\n" +
            $"<document>\n{documentText}\n</document>", ct);

    public Task<string> AskAsync(string question, string context, CancellationToken ct = default) =>
        SendAsync(
            "Answer the question using only the material below. If the answer is not there, say so.\n\n" +
            $"<material>\n{context}\n</material>\n\nQuestion: {question}", ct);

    private async Task<string> SendAsync(string prompt, CancellationToken ct)
    {
        var o = options.Value;
        if (string.IsNullOrWhiteSpace(o.ApiKey))
            throw new BadRequestException(
                "The AI assistant is not configured. Set Anthropic:ApiKey (use dotnet user-secrets).");

        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/messages");
        request.Headers.Add("x-api-key", o.ApiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Content = JsonContent.Create(new
        {
            model = o.Model,
            max_tokens = o.MaxTokens,
            system = SystemPrompt,
            messages = new[] { new { role = "user", content = prompt } }
        });

        using var response = await http.SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new ExternalServiceException($"The AI service returned an error ({(int)response.StatusCode}).");

        using var json = JsonDocument.Parse(body);
        var text = new StringBuilder();
        foreach (var block in json.RootElement.GetProperty("content").EnumerateArray())
        {
            if (block.GetProperty("type").GetString() == "text")
                text.Append(block.GetProperty("text").GetString());
        }
        return text.ToString();
    }
}
