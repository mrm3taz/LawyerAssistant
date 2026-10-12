using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Infrastructure.Ai;
using LawyerAssistant.Infrastructure.Identity;
using LawyerAssistant.Infrastructure.Jobs;
using LawyerAssistant.Infrastructure.Persistence;
using LawyerAssistant.Infrastructure.Persistence.Interceptors;
using LawyerAssistant.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LawyerAssistant.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection s, IConfiguration cfg)
    {
        // Current user
        s.AddHttpContextAccessor();
        s.AddScoped<ICurrentUser, CurrentUser>();
        s.AddScoped<IUserDirectory, UserDirectory>();

        // Database
        s.AddScoped<AuditSaveChangesInterceptor>();
        s.AddDbContext<AppDbContext>((sp, o) => o
            .UseNpgsql(cfg.GetConnectionString("Default"))
            .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));
        s.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // Identity (users, roles, password rules, lockout)
        s.AddIdentityCore<AppUser>(o =>
            {
                o.Password.RequiredLength = 10;
                o.User.RequireUniqueEmail = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        // JWT
        s.Configure<JwtOptions>(cfg.GetSection("Jwt"));
        s.AddSingleton<IJwtTokenService, JwtTokenService>();

        // Files
        s.Configure<StorageOptions>(cfg.GetSection("Storage"));
        s.AddSingleton<IFileStorage, LocalFileStorage>();

        // AI
        s.Configure<AnthropicOptions>(cfg.GetSection("Anthropic"));
        s.AddHttpClient<IAiAssistant, ClaudeAssistant>(c =>
        {
            c.BaseAddress = new Uri("https://api.anthropic.com/");
            c.Timeout = TimeSpan.FromSeconds(120);
        });

        // Background jobs
        s.AddHostedService<DeadlineReminderJob>();

        return s;
    }
}
