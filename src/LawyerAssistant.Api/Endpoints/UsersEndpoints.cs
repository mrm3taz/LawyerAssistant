using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Contracts.Users;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Endpoints;

public static class UsersEndpoints
{
    public static void MapUsers(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/users");

        // The full account list (all emails and roles) is for admins only.
        g.MapGet("/", List).RequireAuthorization(p => p.RequireRole(Roles.Admin));
        g.MapPut("/{id:guid}/role", SetRole).RequireAuthorization(p => p.RequireRole(Roles.Admin));
        g.MapPut("/{id:guid}/active", SetActive).RequireAuthorization(p => p.RequireRole(Roles.Admin));

        // Lawyers can see the other lawyers (name and email only), to invite them to a case.
        g.MapGet("/lawyers", Lawyers).RequireAuthorization(Policies.Staff);
    }

    private static async Task<IResult> List(UserManager<AppUser> users, CancellationToken ct)
    {
        var list = await users.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync(ct);

        var result = new List<UserDto>();
        foreach (var u in list)
        {
            var roles = await users.GetRolesAsync(u);
            result.Add(new UserDto(u.Id, u.FullName, u.Email ?? "", roles.ToList(), u.IsActive));
        }
        return Results.Ok(result);
    }

    private static async Task<IResult> Lawyers(UserManager<AppUser> users)
    {
        var lawyers = await users.GetUsersInRoleAsync(Roles.Lawyer);

        var result = lawyers
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new UserDto(u.Id, u.FullName, u.Email ?? "", new List<string> { Roles.Lawyer }, u.IsActive))
            .ToList();

        return Results.Ok(result);
    }

    private static async Task<IResult> SetRole(
        Guid id, SetUserRoleRequest req, UserManager<AppUser> users, ICurrentUser me)
    {
        var role = req.Role?.Trim() ?? "";
        if (role.Length > 0 && !Roles.All.Contains(role))
            return Results.BadRequest(new { error = $"Role must be one of: {string.Join(", ", Roles.All)}." });

        var target = await users.FindByIdAsync(id.ToString());
        if (target is null) return Results.NotFound();

        if (id == me.UserId && role != Roles.Admin)
            return Results.BadRequest(new { error = "You cannot remove your own admin role." });

        var current = await users.GetRolesAsync(target);

        var toRemove = current.Where(r => r != role).ToList();
        if (toRemove.Count > 0)
        {
            var removed = await users.RemoveFromRolesAsync(target, toRemove);
            if (!removed.Succeeded)
                return Results.BadRequest(new { error = string.Join(" ", removed.Errors.Select(e => e.Description)) });
        }

        if (role.Length > 0 && !current.Contains(role))
        {
            var added = await users.AddToRoleAsync(target, role);
            if (!added.Succeeded)
                return Results.BadRequest(new { error = string.Join(" ", added.Errors.Select(e => e.Description)) });
        }

        return Results.NoContent();
    }

    private static async Task<IResult> SetActive(
        Guid id, SetUserActiveRequest req, UserManager<AppUser> users, ICurrentUser me)
    {
        var target = await users.FindByIdAsync(id.ToString());
        if (target is null) return Results.NotFound();

        if (id == me.UserId && !req.IsActive)
            return Results.BadRequest(new { error = "You cannot deactivate your own account." });

        target.IsActive = req.IsActive;
        var result = await users.UpdateAsync(target);
        return result.Succeeded
            ? Results.NoContent()
            : Results.BadRequest(new { error = string.Join(" ", result.Errors.Select(e => e.Description)) });
    }
}
