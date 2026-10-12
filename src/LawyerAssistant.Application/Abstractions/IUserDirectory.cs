namespace LawyerAssistant.Application.Abstractions;

/// <summary>Roles are only filled in by FindByEmailAsync.</summary>
public record DirectoryUser(Guid Id, string FullName, string Email, IReadOnlyList<string> Roles, bool IsActive);

/// <summary>Lets the application layer look up user accounts without knowing about ASP.NET Identity.</summary>
public interface IUserDirectory
{
    Task<Dictionary<Guid, DirectoryUser>> GetUsersAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
    Task<DirectoryUser?> FindByEmailAsync(string email, CancellationToken ct = default);
}
