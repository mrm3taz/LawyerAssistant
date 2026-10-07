using LawyerAssistant.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace LawyerAssistant.Infrastructure.Storage;

public class StorageOptions
{
    /// <summary>Leave empty to use ./App_Data/files next to the API. Must NOT be inside wwwroot.</summary>
    public string RootPath { get; set; } = "";
}

public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(IOptions<StorageOptions> options)
    {
        var configured = options.Value.RootPath;
        _root = Path.GetFullPath(string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Directory.GetCurrentDirectory(), "App_Data", "files")
            : configured);
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken ct = default)
    {
        // The stored name is random. Only a sanitized extension is kept from the user's file name.
        var ext = Path.GetExtension(fileName);
        if (ext.Length > 10 || ext.Any(c => c != '.' && !char.IsLetterOrDigit(c)))
            ext = "";

        var now = DateTime.UtcNow;
        var relative = Path.Combine(now.ToString("yyyy"), now.ToString("MM"), Guid.NewGuid().ToString("N") + ext);
        var full = Resolve(relative);

        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await using var file = File.Create(full);
        await content.CopyToAsync(file, ct);

        return relative.Replace('\\', '/');
    }

    public Task<Stream> OpenReadAsync(string path, CancellationToken ct = default)
    {
        Stream stream = File.OpenRead(Resolve(path));
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string path, CancellationToken ct = default)
    {
        var full = Resolve(path);
        if (File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }

    // Blocks "../" tricks: the final path must stay inside the storage root.
    private string Resolve(string relative)
    {
        var full = Path.GetFullPath(Path.Combine(_root, relative));
        if (!full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Invalid storage path.");
        return full;
    }
}
