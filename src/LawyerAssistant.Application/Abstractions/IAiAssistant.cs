namespace LawyerAssistant.Application.Abstractions;

public interface IAiAssistant
{
    Task<string> SummarizeAsync(string documentText, CancellationToken ct = default);
    Task<string> AskAsync(string question, string context, CancellationToken ct = default);
}
