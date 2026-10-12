using LawyerAssistant.Application.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Infrastructure.Identity;

public class UserDirectory(UserManager<AppUser> users) : IUserDirectory
{
    public async Task<Dictionary<Guid, DirectoryUser>> GetUsersAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return new Dictionary<Guid, DirectoryUser>();

        var rows = await users.Users.AsNoTracking()
            .Where(u => list.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.Email, u.IsActive })
            .ToListAsync(ct);

        return rows.ToDictionary(
            u => u.Id,
            u => new DirectoryUser(u.Id, u.FullName, u.Email ?? "", Array.Empty<string>(), u.IsActive));
    }

    public async Task<DirectoryUser?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null) return null;

        var roles = await users.GetRolesAsync(user);
        return new DirectoryUser(user.Id, user.FullName, user.Email ?? "", roles.ToList(), user.IsActive);
    }
}
