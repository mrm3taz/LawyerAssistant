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
    /// migrations and resets the admin to the configured password.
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

        var cfg = sp.GetRequiredService<IConfiguration>();
        var email = cfg["Seed:AdminEmail"];
        var password = cfg["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Seed:AdminEmail / Seed:AdminPassword are not configured. No admin user was created.");
            return;
        }

        var users = sp.GetRequiredService<UserManager<AppUser>>();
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
        else if (migrate)
        {
            admin.PasswordHash = users.PasswordHasher.HashPassword(admin, password);
            admin.IsActive = true;
            admin.LockoutEnd = null;
            admin.AccessFailedCount = 0;
            await users.UpdateAsync(admin);

            if (!await users.IsInRoleAsync(admin, Roles.Admin))
                await users.AddToRoleAsync(admin, Roles.Admin);

            logger.LogInformation("Reset admin user {Email} to the configured password.", email);
        }
    }
}
