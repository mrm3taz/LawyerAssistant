// Disposable Render Free demo only. No application source files are replaced.
// Initialize an empty demo database, then launch API on loopback and public Web
// on the one Render-proxied port. Never use with real lawyer/client records.
using System.Diagnostics;
using System.Runtime.InteropServices;
using LawyerAssistant.Infrastructure;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

static string Required(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } value
    ? value : throw new InvalidOperationException($"Missing required environment variable: {key}");

Process? api = null;
Process? web = null;
try
{
    if (!string.Equals(Required("ASPNETCORE_ENVIRONMENT"), "Staging", StringComparison.Ordinal))
        throw new InvalidOperationException("This demo launcher requires ASPNETCORE_ENVIRONMENT=Staging.");

    _ = Required("Seed__AdminEmail");
    _ = Required("Seed__AdminPassword");
    _ = Required("Jwt__Key");

    var dbUrl = new Uri(Required("RENDER_DATABASE_URL"));
    if (dbUrl.Scheme is not ("postgres" or "postgresql"))
        throw new InvalidOperationException("RENDER_DATABASE_URL is not a PostgreSQL URL.");
    var parts = dbUrl.UserInfo.Split(':', 2);
    if (parts.Length != 2 || string.IsNullOrEmpty(dbUrl.AbsolutePath.Trim('/')))
        throw new InvalidOperationException("Invalid Render PostgreSQL connection URL.");
    var connection = new NpgsqlConnectionStringBuilder
    {
        Host = dbUrl.Host,
        Port = dbUrl.IsDefaultPort ? 5432 : dbUrl.Port,
        Username = Uri.UnescapeDataString(parts[0]),
        Password = Uri.UnescapeDataString(parts[1]),
        Database = Uri.UnescapeDataString(dbUrl.AbsolutePath.TrimStart('/')),
        SslMode = SslMode.Prefer // Internal Render connection; don't force external-URL TLS settings.
    };
    Environment.SetEnvironmentVariable("ConnectionStrings__Default", connection.ConnectionString);
    Environment.SetEnvironmentVariable("Api__BaseUrl", "http://127.0.0.1:5114");

    // Run EF Core migrations and seed the first demo admin without running the
    // public API or website in Development mode.
    Console.WriteLine("Initializing the disposable Render demo database...");
    var host = Host.CreateApplicationBuilder(args);
    host.Services.AddInfrastructure(host.Configuration);
    using (var provider = host.Services.BuildServiceProvider())
        await provider.InitializeDatabaseAsync(migrate: true);

    var webPortString = Environment.GetEnvironmentVariable("PORT") ?? "10000";
    if (!int.TryParse(webPortString, out var webPort) || webPort < 1 || webPort > 65535)
        throw new InvalidOperationException("PORT must be a valid TCP port.");

    static Process StartService(string path, string urls)
    {
        // A published ASP.NET Core app must start with its own content root.
        // Starting both apps from /app causes static assets and appsettings to
        // resolve against the wrong directory, leaving the Blazor site blank.
        var appDir = Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException($"Invalid application path: {path}");
        if (!File.Exists(path))
            throw new FileNotFoundException("Published application not found.", path);
        var info = new ProcessStartInfo("dotnet", path)
        {
            UseShellExecute = false,
            WorkingDirectory = appDir
        };
        Console.WriteLine($"Launching {Path.GetFileName(path)} with content root {appDir}.");
        info.Environment["ASPNETCORE_ENVIRONMENT"] = "Staging";
        info.Environment["DOTNET_ENVIRONMENT"] = "Staging";
        info.Environment["ASPNETCORE_URLS"] = urls;
        return Process.Start(info) ?? throw new InvalidOperationException($"Could not launch {path}.");
    }

    api = StartService("/app/api/LawyerAssistant.Api.dll", "http://127.0.0.1:5114");
    web = StartService("/app/web/LawyerAssistant.Web.dll", $"http://0.0.0.0:{webPort}");

    Console.WriteLine($"Demo started. Public Web listens on {webPort}; API listens on loopback only.");
    using var stopping = new CancellationTokenSource();
    using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
    {
        context.Cancel = true;
        stopping.Cancel();
    });
    using var sigint = PosixSignalRegistration.Create(PosixSignal.SIGINT, context =>
    {
        context.Cancel = true;
        stopping.Cancel();
    });

    await Task.WhenAny(api.WaitForExitAsync(), web.WaitForExitAsync(),
        Task.Delay(Timeout.InfiniteTimeSpan, stopping.Token));
    Console.Error.WriteLine("A service stopped or the container is shutting down.");
    return 1;
}
catch (Exception ex)
{
    // Never print the connection URL or secrets. Framework exceptions may be more verbose
    // in the underlying child process logs; use synthetic data only.
    Console.Error.WriteLine($"Render demo failed: {ex.GetType().Name}: {ex.Message}");
    return 1;
}
finally
{
    foreach (var child in new[] { api, web })
    {
        if (child is null) continue;
        try { if (!child.HasExited) child.Kill(entireProcessTree: false); }
        catch (InvalidOperationException) { }
        finally { child.Dispose(); }
    }
}
