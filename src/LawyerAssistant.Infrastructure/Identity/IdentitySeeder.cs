using LawyerAssistant.Domain.Common;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LawyerAssistant.Infrastructure.Identity;

public static class IdentitySeeder
{
    /// <summary>
    /// Creates the roles and the first admin. When migrate = true (development) it also applies
    /// migrations. Existing credentials are never reset on application startup.
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, bool migrate)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");

        if (migrate)
            await sp.GetRequiredService<AppDbContext>().Database.MigrateAsync();

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }

        var users = sp.GetRequiredService<UserManager<AppUser>>();
        // Older public signups had no role and waited for admin approval. Migrate only
        // active, unassigned accounts to the least-privileged Client role. This does
        // NOT grant any case visibility; a lawyer must still invite each client.
        foreach (var pending in await users.Users.Where(u => u.IsActive).ToListAsync())
        {
            if ((await users.GetRolesAsync(pending)).Count == 0)
                await users.AddToRoleAsync(pending, Roles.Client);
        }

        var cfg = sp.GetRequiredService<IConfiguration>();
        var email = cfg["Seed:AdminEmail"];
        var password = cfg["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:AdminEmail / Seed:AdminPassword are not configured. No admin user was created.");
            return;
        }

        var admin = await users.FindByEmailAsync(email);

        if (admin is null)
        {
            admin = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Administrator" };
            var result = await users.CreateAsync(admin, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    "Could not create the admin user: " + string.Join("; ", result.Errors.Select(e => e.Description)));

            await users.AddToRoleAsync(admin, Roles.Admin);
            logger.LogInformation("Created admin user {Email}.", email);
        }
    }
}
