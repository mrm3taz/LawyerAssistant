using LawyerAssistant.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LawyerAssistant.Infrastructure.Jobs;

/// <summary>
/// Runs every hour, finds deadlines that are close and marks the reminder as sent.
/// For now it only logs. Plug in email / WhatsApp / push where marked below.
/// </summary>
public class DeadlineReminderJob(IServiceScopeFactory scopes, ILogger<DeadlineReminderJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Deadline reminder run failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

        var now = DateTime.UtcNow;
        var horizon = now.AddDays(30);

        var candidates = await db.Deadlines
            .Where(d => !d.IsCompleted && d.ReminderSentAtUtc == null && d.DueAtUtc <= horizon)
            .ToListAsync(ct);

        var due = candidates.Where(d => d.DueAtUtc <= now.AddDays(d.ReminderDaysBefore)).ToList();
        if (due.Count == 0) return;

        foreach (var d in due)
        {
            // TODO: send the real notification here (email, push, ...).
            logger.LogWarning("REMINDER: deadline '{Title}' for case {CaseId} is due {Due:u}.",
                d.Title, d.CaseId, d.DueAtUtc);
            d.ReminderSentAtUtc = now;
        }

        await db.SaveChangesAsync(ct);
    }
}
