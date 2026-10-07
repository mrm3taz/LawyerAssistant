namespace LawyerAssistant.Application.Abstractions;

public interface IFileStorage
{
    /// <summary>Stores the file and returns a relative storage path.</summary>
    Task<string> SaveAsync(Stream content, string fileName, CancellationToken ct = default);
    Task<Stream> OpenReadAsync(string path, CancellationToken ct = default);
    Task DeleteAsync(string path, CancellationToken ct = default);
}
