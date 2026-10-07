using System.Security.Claims;
using LawyerAssistant.Contracts.Auth;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace LawyerAssistant.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth");

        g.MapPost("/login", Login).AllowAnonymous();
        g.MapGet("/me", Me).RequireAuthorization();
        g.MapPost("/register", Register).RequireAuthorization(p => p.RequireRole(Roles.Admin));
    }

    private static async Task<IResult> Login(LoginRequest req, UserManager<AppUser> users, IJwtTokenService tokens)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrEmpty(req.Password))
            return Results.BadRequest(new { error = "Email and password are required." });

        var user = await users.FindByEmailAsync(req.Email);
        if (user is null || !user.IsActive)
            return Results.Unauthorized();

        if (await users.IsLockedOutAsync(user))
            return Results.Problem("Account is temporarily locked. Try again later.",
                statusCode: StatusCodes.Status423Locked);

        if (!await users.CheckPasswordAsync(user, req.Password))
        {
            await users.AccessFailedAsync(user);
            return Results.Unauthorized();
        }

        await users.ResetAccessFailedCountAsync(user);

        var roles = await users.GetRolesAsync(user);
        var (token, expires) = tokens.CreateToken(user, roles);

        return Results.Ok(new LoginResponse(token, expires, user.Email!, user.FullName, roles.ToList()));
    }

    private static IResult Me(ClaimsPrincipal user) => Results.Ok(new
    {
        id = user.FindFirst("sub")?.Value,
        email = user.FindFirst("email")?.Value,
        name = user.FindFirst("name")?.Value,
        roles = user.FindAll("role").Select(c => c.Value).ToList()
    });

    private static async Task<IResult> Register(RegisterUserRequest req, UserManager<AppUser> users)
    {
        if (!Roles.All.Contains(req.Role))
            return Results.BadRequest(new { error = $"Role must be one of: {string.Join(", ", Roles.All)}." });

        var user = new AppUser
        {
            UserName = req.Email,
            Email = req.Email,
            FullName = req.FullName,
            EmailConfirmed = true
        };

        var result = await users.CreateAsync(user, req.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            return Results.ValidationProblem(errors);
        }

        await users.AddToRoleAsync(user, req.Role);
        return Results.Created($"/api/auth/users/{user.Id}", new { user.Id, user.Email, req.Role });
    }
}
