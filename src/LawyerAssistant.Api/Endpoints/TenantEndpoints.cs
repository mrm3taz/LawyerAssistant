using System.Security.Cryptography;
using System.Text;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Common;
using LawyerAssistant.Contracts.Tenants;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Domain.Tenants;
using LawyerAssistant.Api.Endpoints;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Endpoints;

public static class TenantEndpoints
{
    public static void MapTenants(this IEndpointRouteBuilder app)
    {
        var staff = app.MapGroup("/api/tenants").RequireAuthorization(Policies.Staff);
        staff.MapGet("/", ListAsync);
        staff.MapGet("/{id:guid}", GetAsync);
        staff.MapPost("/", CreateAsync);
        staff.MapPut("/{id:guid}", UpdateAsync);
        staff.MapDelete("/{id:guid}", DeleteAsync);
        staff.MapPost("/{id:guid}/invitation", InviteAsync);

        var portal = app.MapGroup("/api/tenant-portal").RequireAuthorization(p => p.RequireRole(Roles.Client));
        portal.MapGet("/", MyTenantsAsync);
        portal.MapPost("/claim", ClaimAsync);
    }

    private static IQueryable<Tenant> Manageable(AppDbContext db, ICurrentUser user) =>
        user.IsAdmin ? db.Tenants : db.Tenants.Where(t => t.LawyerUserId == user.UserId);

    private static async Task<Tenant> GetManagedAsync(Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct) =>
        await Manageable(db, user).FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new NotFoundException("Tenant not found.");

    private static TenantDto ToDto(Tenant t) => new()
    {
        Id = t.Id, FullName = t.FullName, Email = t.Email, Phone = t.Phone,
        NationalId = t.NationalId, Address = t.Address, PortalLinked = t.PortalUserId.HasValue,
        RecurringAmountJod = t.RecurringAmountJod, BillingEveryMonths = t.BillingEveryMonths,
        NextBillingDate = t.NextBillingDate, AutoBillingEnabled = t.AutoBillingEnabled, SmsOptIn = t.SmsOptIn
    };

    private static async Task ApplyOverdueAsync(List<TenantDto> dtos, AppDbContext db, CancellationToken ct)
    {
        var ids = dtos.Select(t => t.Id).ToList();
        var today = BillingNumbering.JordanToday();
        var amounts = await db.BillingForms.AsNoTracking()
            .Where(b => b.TenantId.HasValue && ids.Contains(b.TenantId.Value) &&
                b.PublishedAtUtc != null && b.PaidAtUtc == null && b.AmountJod > 0 &&
                b.DueDate.HasValue && b.DueDate.Value < today)
            .GroupBy(b => b.TenantId!.Value)
            .Select(g => new { Id = g.Key, Total = g.Sum(b => b.AmountJod ?? 0m), Count = g.Count() })
            .ToListAsync(ct);
        var map = amounts.ToDictionary(x => x.Id);
        foreach (var dto in dtos)
            if (map.TryGetValue(dto.Id, out var row))
            { dto.OverdueAmountJod = row.Total; dto.OverdueBillCount = row.Count; }
    }
    private static async Task<IResult> ListAsync(AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var dtos = (await Manageable(db, user).AsNoTracking().OrderBy(t => t.FullName)
            .Take(500).ToListAsync(ct)).Select(ToDto).ToList();
        await ApplyOverdueAsync(dtos, db, ct);
        return Results.Ok(dtos);
    }
    private static async Task<IResult> GetAsync(Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var dtos = new List<TenantDto> { ToDto(await GetManagedAsync(id, db, user, ct)) };
        await ApplyOverdueAsync(dtos, db, ct);
        return Results.Ok(dtos[0]);
    }

    private static string? Validate(TenantSaveRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 250)
            return "Enter a tenant name (up to 250 characters).";
        if (!string.IsNullOrWhiteSpace(request.Email) && !EmailValidation.IsValid(request.Email))
            return "Invalid email address.";
        if ((request.Email?.Length ?? 0) > 254 || (request.Phone?.Length ?? 0) > 50 ||
            (request.NationalId?.Length ?? 0) > 100 || (request.Address?.Length ?? 0) > 1000)
            return "One or more fields are too long.";
        if (request.BillingEveryMonths is < 1 or > 12) return "Billing frequency must be between 1 and 12 months.";
        if (request.RecurringAmountJod is < 0 or > 100_000_000) return "Invalid recurring amount.";
        if (request.AutoBillingEnabled &&
            (request.RecurringAmountJod is null or <= 0 || !request.NextBillingDate.HasValue))
            return "Set the bill amount and first issue date before enabling automatic billing.";
        return null;
    }

    private static void SetFields(Tenant t, TenantSaveRequest req)
    {
        t.FullName = req.FullName.Trim();
        t.Email = req.Email?.Trim();
        t.Phone = req.Phone?.Trim();
        t.NationalId = req.NationalId?.Trim();
        t.Address = req.Address?.Trim();
        t.RecurringAmountJod = req.RecurringAmountJod;
        t.BillingEveryMonths = req.BillingEveryMonths;
        t.NextBillingDate = req.NextBillingDate;
        t.AutoBillingEnabled = req.AutoBillingEnabled;
        t.SmsOptIn = req.SmsOptIn;
    }

    private static async Task<IResult> CreateAsync(TenantSaveRequest req, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.UserId is not { } id) return Results.Unauthorized();
        if (Validate(req) is { } error) return Results.BadRequest(new { error });
        var tenant = new Tenant { LawyerUserId = id };
        SetFields(tenant, req);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/tenants/{tenant.Id}", new IdResponse(tenant.Id));
    }

    private static async Task<IResult> UpdateAsync(Guid id, TenantSaveRequest req, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (Validate(req) is { } error) return Results.BadRequest(new { error });
        var tenant = await GetManagedAsync(id, db, user, ct);
        SetFields(tenant, req);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteAsync(Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var tenant = await GetManagedAsync(id, db, user, ct);
        if (await db.BillingForms.AnyAsync(f => f.TenantId == id, ct))
            return Results.Conflict(new { error = "Delete the tenant's forms first, or retain their tenant record." });
        tenant.IsDeleted = true;
        tenant.InvitationHash = null;
        tenant.InvitationExpiresAtUtc = null;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> InviteAsync(Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var tenant = await GetManagedAsync(id, db, user, ct);
        if (tenant.PortalUserId.HasValue)
            return Results.Conflict(new { error = "This tenant already has a linked portal account." });
        // High-entropy, single-use token. Never store the plaintext in the database.
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        tenant.InvitationHash = Hash(code);
        tenant.InvitationExpiresAtUtc = DateTime.UtcNow.AddDays(7);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new TenantInvitationResponse(code, tenant.InvitationExpiresAtUtc.Value));
    }

    private static async Task<IResult> MyTenantsAsync(AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.UserId is not { } id) return Results.Unauthorized();
        return Results.Ok((await db.Tenants.AsNoTracking().Where(t => t.PortalUserId == id)
            .OrderBy(t => t.FullName).ToListAsync(ct)).Select(ToDto).ToList());
    }

    private static async Task<IResult> ClaimAsync(TenantClaimRequest req, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.UserId is not { } id) return Results.Unauthorized();
        var code = req.Code?.Trim().ToUpperInvariant() ?? "";
        if (code.Length != 48 || code.Any(c => !Uri.IsHexDigit(c)))
            return Results.BadRequest(new { error = "Invalid invitation code." });
        var hash = Hash(code);
        // Atomic claim: two accounts racing with the same code cannot both succeed.
        var changed = await db.Tenants.Where(t => t.InvitationHash == hash &&
                t.InvitationExpiresAtUtc > DateTime.UtcNow && t.PortalUserId == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(t => t.PortalUserId, (Guid?)id)
                .SetProperty(t => t.InvitationHash, (string?)null)
                .SetProperty(t => t.InvitationExpiresAtUtc, (DateTime?)null)
                .SetProperty(t => t.UpdatedAtUtc, DateTime.UtcNow)
                .SetProperty(t => t.UpdatedBy, (Guid?)id), ct);
        return changed == 1 ? Results.NoContent() :
            Results.BadRequest(new { error = "Invitation is invalid, expired, or already used." });
    }

    private static string Hash(string code) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(code)));
}
