using LawyerAssistant.Contracts.Users;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Endpoints;

public static class UsersEndpoints
{
    public static void MapUsers(this IEndpointRouteBuilder app)
    {
        // Small firm: every signed-in user can see the staff list (needed to pick a lawyer, show names).
        app.MapGet("/api/users", async (UserManager<AppUser> users, CancellationToken ct) =>
        {
            var list = await users.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync(ct);

            var result = new List<UserDto>();
            foreach (var u in list)
            {
                var roles = await users.GetRolesAsync(u);
                result.Add(new UserDto(u.Id, u.FullName, u.Email ?? "", roles.ToList(), u.IsActive));
            }
            return Results.Ok(result);
        }).RequireAuthorization();
    }
}
