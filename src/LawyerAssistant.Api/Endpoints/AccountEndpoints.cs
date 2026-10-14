using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Contracts.Account;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace LawyerAssistant.Api.Endpoints;

/// <summary>The signed-in user's own profile. Any signed-in account may use these.</summary>
public static class AccountEndpoints
{
    public static void MapAccount(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/account").RequireAuthorization();

        g.MapGet("/profile", GetProfile);
        g.MapPut("/profile", UpdateProfile);
        g.MapPost("/change-password", ChangePassword);
    }

    private static async Task<AppUser?> CurrentAsync(ICurrentUser me, UserManager<AppUser> users) =>
        me.UserId is { } id ? await users.FindByIdAsync(id.ToString()) : null;

    private static async Task<IResult> GetProfile(ICurrentUser me, UserManager<AppUser> users)
    {
        var user = await CurrentAsync(me, users);
        if (user is null) return Results.NotFound();

        var roles = await users.GetRolesAsync(user);
        return Results.Ok(new ProfileDto(user.Id, user.FullName, user.Email ?? "", user.PhoneNumber, roles.ToList()));
    }

    private static async Task<IResult> UpdateProfile(
        UpdateProfileRequest req, ICurrentUser me, UserManager<AppUser> users)
    {
        if (string.IsNullOrWhiteSpace(req.FullName) || req.FullName.Trim().Length > 200)
            return Results.BadRequest(new { error = "Enter your full name (up to 200 characters)." });

        var user = await CurrentAsync(me, users);
        if (user is null) return Results.NotFound();

        user.FullName = req.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(req.PhoneNumber) ? null : req.PhoneNumber.Trim();

        var result = await users.UpdateAsync(user);
        return result.Succeeded
            ? Results.NoContent()
            : Results.BadRequest(new { error = string.Join(" ", result.Errors.Select(e => e.Description)) });
    }

    private static async Task<IResult> ChangePassword(
        ChangePasswordRequest req, ICurrentUser me, UserManager<AppUser> users)
    {
        if (string.IsNullOrEmpty(req.CurrentPassword) || string.IsNullOrEmpty(req.NewPassword))
            return Results.BadRequest(new { error = "Enter your current and new password." });

        var user = await CurrentAsync(me, users);
        if (user is null) return Results.NotFound();

        var result = await users.ChangePasswordAsync(user, req.CurrentPassword, req.NewPassword);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            return Results.ValidationProblem(errors);
        }

        return Results.NoContent();
    }
}
