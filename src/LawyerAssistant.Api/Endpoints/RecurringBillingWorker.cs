using System.Globalization;
using System.Text.Json;
using LawyerAssistant.Domain.Billing;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Endpoints;

/// <summary>
/// Runs at startup and hourly. Issues one rent INVOICE per due cycle, never cash receipts.
/// The tenant-level advisory lock and unique billing period constraint make retries safe.
/// Requires the API to be running; for real production use a durable scheduler/monitor.
/// </summary>
public sealed class RecurringBillingWorker(IServiceScopeFactory scopes, ILogger<RecurringBillingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        do
        {
            try { await IssueDueAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Recurring billing check failed"); }
            try { await Task.Delay(TimeSpan.FromHours(1), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        } while (!stoppingToken.IsCancellationRequested);
    }

    private async Task IssueDueAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var today = BillingNumbering.JordanToday();
        // Limit each pass, so misconfigured old accounts cannot flood records at startup.
        var dueTenants = await db.Tenants.AsNoTracking()
            .Where(t => t.AutoBillingEnabled && t.NextBillingDate != null && t.NextBillingDate <= today)
            .OrderBy(t => t.NextBillingDate).Select(t => t.Id).Take(100).ToListAsync(ct);
        foreach (var id in dueTenants)
        {
            try { await IssueForTenantAsync(id, today, ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) { logger.LogError(ex, "Could not issue recurring tenant billing for {TenantId}", id); }
        }
    }

    private async Task IssueForTenantAsync(Guid id, DateOnly today, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // One writer per tenant, even when multiple API instances are running.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({88422}, {id.GetHashCode()})", ct);
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null || !tenant.AutoBillingEnabled || tenant.RecurringAmountJod is null or <= 0 ||
            tenant.BillingEveryMonths is < 1 or > 12 || tenant.NextBillingDate is null)
            return;
        var profile = await db.BillingProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.LawyerUserId == tenant.LawyerUserId, ct);
        var iterations = 0;
        while (tenant.NextBillingDate <= today && iterations++ < 12)
        {
            var due = tenant.NextBillingDate.Value;
            var exists = await db.BillingForms.IgnoreQueryFilters().AnyAsync(b => b.TenantId == id && b.BillingPeriodStart == due, ct);
            if (!exists)
            {
                var amount = tenant.RecurringAmountJod.Value;
                var fields = new Dictionary<string, string>
                {
                    ["service"] = $"Rent / أجرة الإيجار ({due:yyyy-MM})",
                    ["amount"] = amount.ToString("0.00", CultureInfo.InvariantCulture),
                    ["dueDate"] = due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                };
                db.BillingForms.Add(new BillingForm
                {
                    TenantId = id, LawyerUserId = tenant.LawyerUserId,
                    TemplateKey = "Invoice", Number = await BillingNumbering.NextAsync(db, "INV", due, ct),
                    AmountJod = amount, DueDate = due, BillingPeriodStart = due,
                    FieldsJson = JsonSerializer.Serialize(fields),
                    BrandingJson = profile?.SettingsJson ?? "{}",
                    PublishedAtUtc = DateTime.UtcNow
                });
                logger.LogInformation("Recurring invoice issued for tenant {TenantId}, period {Period}", id, due);
            }
            tenant.NextBillingDate = due.AddMonths(tenant.BillingEveryMonths);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
