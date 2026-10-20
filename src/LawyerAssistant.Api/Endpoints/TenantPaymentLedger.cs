using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Endpoints;

/// <summary>
/// Tenant rent ledger. Published invoices create debts, published cash receipts
/// explicitly applied to rent are credits. Credits are applied to oldest unpaid
/// invoices by due date. Drafts, non-rent receipts, deleted documents and
/// manually settled invoices do not affect the outstanding amount.
/// No stored invoice balance is mutated: deletion/reversal is reflected on read.
/// </summary>
internal static class TenantPaymentLedger
{
    internal sealed class Balance
    {
        public Dictionary<Guid, decimal> RemainingByInvoice { get; } = new();
        public decimal Outstanding { get; set; }
        public decimal Overdue { get; set; }
        public int OverdueCount { get; set; }
        public decimal Credit { get; set; }
    }

    internal static async Task<Dictionary<Guid, Balance>> LoadAsync(AppDbContext db,
        IEnumerable<Guid> tenantIds, CancellationToken ct)
    {
        var ids = tenantIds.Distinct().ToArray();
        if (ids.Length == 0) return new();
        var entries = await db.BillingForms.AsNoTracking()
            .Where(f => f.TenantId.HasValue && ids.Contains(f.TenantId.Value) &&
                f.PublishedAtUtc != null && (f.TemplateKey == "Invoice" ||
                    (f.TemplateKey == "CashReceipt" && f.AppliesToTenantBalance)))
            .Select(f => new Entry(f.Id, f.TenantId!.Value, f.TemplateKey,
                f.AmountJod, f.DueDate, f.CreatedAtUtc, f.PaidAtUtc))
            .ToListAsync(ct);

        var today = BillingNumbering.JordanToday();
        var balances = new Dictionary<Guid, Balance>();
        foreach (var group in entries.GroupBy(e => e.TenantId))
        {
            var balance = new Balance();
            // Every linked published receipt is already evidence of money received;
            // do not add a second credit when its PaidAtUtc is set.
            var unallocated = group.Where(e => e.Type == "CashReceipt" && e.Amount > 0)
                .Sum(e => e.Amount ?? 0m);
            foreach (var bill in group.Where(e => e.Type == "Invoice")
                .OrderBy(e => e.DueDate ?? DateOnly.MaxValue)
                .ThenBy(e => e.CreatedAtUtc).ThenBy(e => e.Id))
            {
                var initial = bill.PaidAtUtc.HasValue ? 0m : Math.Max(0m, bill.Amount ?? 0m);
                var applied = Math.Min(initial, unallocated);
                var remaining = initial - applied;
                unallocated -= applied;
                balance.RemainingByInvoice[bill.Id] = remaining;
                balance.Outstanding += remaining;
                if (remaining > 0m && bill.DueDate.HasValue && bill.DueDate.Value < today)
                {
                    balance.Overdue += remaining;
                    balance.OverdueCount++;
                }
            }
            balance.Credit = unallocated;
            balances[group.Key] = balance;
        }
        return balances;
    }

    private sealed record Entry(Guid Id, Guid TenantId, string Type, decimal? Amount,
        DateOnly? DueDate, DateTime CreatedAtUtc, DateTime? PaidAtUtc);
}
