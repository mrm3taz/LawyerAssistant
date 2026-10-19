using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Endpoints;

// Call only inside a PostgreSQL transaction. The advisory lock serializes
// sequential identifiers across API instances and the recurring billing job.
internal static class BillingNumbering
{
    internal static DateOnly JordanToday() => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Amman")));

    internal static async Task<string> NextAsync(AppDbContext db, string prefix, DateOnly date, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Billing number assignment requires a transaction.");
        if (prefix is not ("CR" or "INV" or "PV" or "LA" or "LS" or "LN"))
            throw new ArgumentException("Unknown billing prefix.", nameof(prefix));

        // One lock per prefix and calendar month, independent of a lawyer account.
        var scope = 70421;
        var key = date.Year * 10000 + date.Month * 100 + (prefix switch
        {
            "CR" => 1, "INV" => 2, "PV" => 3, "LA" => 4, "LS" => 5, _ => 6
        });
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({scope}, {key})", ct);
        var stem = prefix + "-" + date.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture) + "-";
        var numbers = await db.BillingForms.IgnoreQueryFilters().AsNoTracking()
            .Where(f => f.Number.StartsWith(stem)).Select(f => f.Number).ToListAsync(ct);
        var next = numbers.Select(n => n[stem.Length..]).Where(s => s.Length == 4 &&
                s.All(char.IsAsciiDigit)).Select(int.Parse).DefaultIfEmpty().Max() + 1;
        if (next > 9999) throw new InvalidOperationException("Monthly billing sequence exhausted.");
        return stem + next.ToString("D4");
    }
}
