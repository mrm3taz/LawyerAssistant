using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Billing;
using LawyerAssistant.Contracts.Common;
using LawyerAssistant.Domain.Billing;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Domain.Tenants;
using LawyerAssistant.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Api.Endpoints;

public static class BillingEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static void MapBilling(this IEndpointRouteBuilder app)
    {
        var all = app.MapGroup("/api/billing").RequireAuthorization(Policies.AnyRole);
        all.MapGet("/", ListAsync);
        all.MapGet("/{id:guid}", GetAsync);

        var staff = app.MapGroup("/api/billing").RequireAuthorization(Policies.Staff);
        staff.MapGet("/profile", ProfileAsync);
        staff.MapGet("/recipients", RecipientsAsync);
        staff.MapPut("/profile", UpdateProfileAsync);
        staff.MapPost("/", CreateAsync);
        staff.MapPut("/{id:guid}", UpdateAsync);
        staff.MapPost("/{id:guid}/publish", PublishAsync);
        staff.MapPost("/{id:guid}/email", EmailAsync);
        staff.MapDelete("/{id:guid}", DeleteAsync);
        staff.MapPost("/{id:guid}/payment", SetPaymentAsync);
        staff.MapPost("/{id:guid}/apply-to-tenant-balance", ApplyReceiptAsync);
        staff.MapPost("/{id:guid}/paid-sms", SendPaymentSmsAsync);
    }

    // Keep case permissions independent from tenant invitations: clients can only see
    // published rental forms explicitly linked to their portal account.
    private static IQueryable<BillingForm> VisibleForms(AppDbContext db, ICurrentUser user)
    {
        var allowedCases = db.Cases.AsNoTracking().VisibleTo(user).Select(c => c.Id);
        var isStaff = user.IsStaff();
        var isAdmin = user.IsAdmin;
        var isLawyer = user.IsInRole(Roles.Lawyer);
        var isClient = user.IsInRole(Roles.Client);
        var userId = user.UserId;
        return db.BillingForms.Where(f =>
            (isStaff || f.PublishedAtUtc != null) &&
            (isAdmin ||
             isLawyer && f.LawyerUserId == userId ||
             f.CaseId.HasValue && allowedCases.Contains(f.CaseId.Value) ||
             f.TenantId.HasValue && isClient && f.Tenant!.PortalUserId == userId ||
             isClient && f.RecipientUserId.HasValue && f.RecipientUserId == userId));
    }

    private static IQueryable<BillingForm> WithParticipants(IQueryable<BillingForm> query) =>
        query.Include(f => f.Case).ThenInclude(c => c!.Client)
            .Include(f => f.Tenant).Include(f => f.LessorClient);

    private static async Task<IResult> ListAsync(Guid? tenantId, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var query = VisibleForms(db, user).AsNoTracking();
        if (tenantId.HasValue) query = query.Where(f => f.TenantId == tenantId);
        var forms = await WithParticipants(query).OrderByDescending(f => f.CreatedAtUtc).Take(300).ToListAsync(ct);
        var ledger = await TenantPaymentLedger.LoadAsync(db,
            forms.Where(f => f.TenantId.HasValue).Select(f => f.TenantId!.Value), ct);
        return Results.Ok(forms.Select(f => ToDto(f, user, LedgerBalance(f, ledger))).ToList());
    }

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var form = await AuthorizedAsync(id, db, user, false, ct);
        var ledger = await TenantPaymentLedger.LoadAsync(db,
            form.TenantId.HasValue ? new[] { form.TenantId.Value } : Array.Empty<Guid>(), ct);
        return Results.Ok(ToDto(form, user, LedgerBalance(form, ledger)));
    }

    private static async Task<IResult> RecipientsAsync(string? email, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        // Lawyers can also find an existing, email-verified portal account by its
        // exact email address, without listing every firm's client directory.
        if (!string.IsNullOrWhiteSpace(email))
        {
            if (!EmailValidation.IsValid(email))
                return Results.BadRequest(new { error = "Enter the client's exact valid email address." });
            var normalized = email.Trim().ToUpperInvariant();
            if (!user.IsAdmin && !await db.Clients.AnyAsync(c => c.OwnerLawyerUserId == user.UserId &&
                c.Email != null && c.Email.ToUpper() == normalized, ct))
                return Results.Ok(Array.Empty<BillingRecipientDto>());
            var verified = await db.Users.AsNoTracking()
                .Where(u => u.IsActive && u.EmailConfirmed && u.NormalizedEmail == normalized &&
                    db.UserRoles.Any(ur => ur.UserId == u.Id &&
                        db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Client)))
                .Select(u => new { u.Id, u.FullName, u.Email }).Take(1).ToListAsync(ct);
            return Results.Ok(verified);
        }
        var accessibleCaseIds = db.Cases.AsNoTracking().VisibleTo(user).Select(c => c.Id);
        var ids = db.CaseClientAccesses.Where(a => accessibleCaseIds.Contains(a.CaseId))
            .Select(a => a.UserId);
        var recipients = await db.Users.AsNoTracking()
            .Where(u => u.IsActive && ids.Contains(u.Id) &&
                db.UserRoles.Any(ur => ur.UserId == u.Id &&
                    db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Client)))
            .OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.FullName, u.Email })
            .Take(500).ToListAsync(ct);
        return Results.Ok(recipients);
    }

    private static async Task<IResult> ProfileAsync(AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.UserId is not { } id) return Results.Unauthorized();
        var profile = await db.BillingProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.LawyerUserId == id, ct);
        return Results.Ok(ParseProfile(profile?.SettingsJson));
    }

    private static async Task<IResult> UpdateProfileAsync(BillingProfileDto profile, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.UserId is not { } id) return Results.Unauthorized();
        var fields = new[] { profile.OfficeNameAr, profile.OfficeNameEn, profile.LawyerNameAr, profile.LawyerNameEn,
            profile.NationalId, profile.AddressAr, profile.AddressEn, profile.Phone, profile.Email };
        if (fields.Any(v => (v?.Length ?? 0) > 300))
            return Results.BadRequest(new { error = "Header fields must be 300 characters or less." });
        if (!string.IsNullOrWhiteSpace(profile.Email) && !EmailValidation.IsValid(profile.Email))
            return Results.BadRequest(new { error = "Use a valid office email address." });
        if (profile.LogoDataUrl is { Length: > 0 } logo)
        {
            var parts = logo.Split(',', 2);
            if (parts.Length != 2 || parts[0] is not ("data:image/png;base64" or "data:image/jpeg;base64"))
                return Results.BadRequest(new { error = "Upload a PNG or JPEG logo." });
            try
            {
                var bytes = Convert.FromBase64String(parts[1]);
                if (bytes.Length > 200_000 || bytes.Length < 8 ||
                    !(parts[0] == "data:image/png;base64" ? bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10}) : bytes.AsSpan().StartsWith(new byte[] {255,216,255})))
                    return Results.BadRequest(new { error = "Logo must be a valid PNG/JPEG under 200 KB." });
            }
            catch (FormatException) { return Results.BadRequest(new { error = "Invalid logo encoding." }); }
        }
        var row = await db.BillingProfiles.FirstOrDefaultAsync(x => x.LawyerUserId == id, ct);
        if (row is null)
        {
            row = new BillingProfile { LawyerUserId = id };
            db.BillingProfiles.Add(row);
        }
        row.SettingsJson = JsonSerializer.Serialize(profile, Json);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateAsync(BillingSaveRequest req, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.UserId is not { } userId) return Results.Unauthorized();
        var template = Validate(req, required: false);
        if (template is null) return Results.BadRequest(new { error = "Invalid form type or fields." });

        Guid? caseId = null;
        Tenant? tenant = null;
        string? recipientName = null;
        if (req.TenantId.HasValue)
        {
            if (req.CaseId != Guid.Empty || req.RecipientUserId.HasValue)
                return Results.BadRequest(new { error = "Tenant forms cannot link a case or a separate recipient." });
            tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == req.TenantId &&
                (user.IsAdmin || t.LawyerUserId == userId), ct);
            if (tenant is null) return Results.NotFound();
            if (req.LessorClientId.HasValue &&
                !await db.Clients.AnyAsync(c => c.Id == req.LessorClientId.Value && (user.IsAdmin || c.OwnerLawyerUserId == userId), ct))
                return Results.BadRequest(new { error = "Choose an existing lessor client." });
        }
        else
        {
            if (req.LessorClientId.HasValue || (req.CaseId != Guid.Empty && req.RecipientUserId.HasValue))
                return Results.BadRequest(new { error = "Choose either a case or a standalone recipient." });
            if (req.CaseId != Guid.Empty)
            {
                await CaseAccess.GetAccessibleAsync(db, user, req.CaseId, ct);
                caseId = req.CaseId;
            }
            if (req.RecipientUserId.HasValue)
            {
                // Only an existing case-linked client portal account can be selected.
                // Assigning an account is an explicit access grant, never an email-name match.
                var caseIds = db.Cases.VisibleTo(user).Select(c => c.Id);
                var recipient = await db.Users.AsNoTracking().Where(u => u.Id == req.RecipientUserId.Value && u.IsActive &&
                    (db.CaseClientAccesses.Any(a => a.UserId == u.Id && caseIds.Contains(a.CaseId)) ||
                     u.EmailConfirmed && req.RecipientEmail != null &&
                     u.NormalizedEmail == req.RecipientEmail.Trim().ToUpper() &&
                     db.Clients.Any(c => (user.IsAdmin || c.OwnerLawyerUserId == userId) &&
                         c.Email != null && c.Email.ToUpper() == req.RecipientEmail.Trim().ToUpper())) &&
                    db.UserRoles.Any(ur => ur.UserId == u.Id &&
                        db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Client)))
                    .Select(u => new { u.FullName }).FirstOrDefaultAsync(ct);
                if (recipient is null) return Results.BadRequest(new { error = "Select an existing authorized client portal account." });
                recipientName = recipient.FullName;
            }
        }

        var profile = await db.BillingProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.LawyerUserId == userId, ct);
        await using var billingTx = await db.Database.BeginTransactionAsync(ct);
        var issuedOn = BillingNumbering.JordanToday();
        var form = new BillingForm
        {
            CaseId = caseId, TenantId = tenant?.Id, LessorClientId = req.LessorClientId,
            RecipientUserId = req.RecipientUserId, RecipientName = recipientName,
            LawyerUserId = userId, TemplateKey = template.Key,
            Number = await BillingNumbering.NextAsync(db, template.Prefix, issuedOn, ct),
            AmountJod = MoneyField(req.Fields), DueDate = DateField(req.Fields),
            AppliesToTenantBalance = tenant is not null && template.Key == "CashReceipt",
            FieldsJson = JsonSerializer.Serialize(req.Fields, Json),
            BrandingJson = JsonSerializer.Serialize(ParseProfile(profile?.SettingsJson), Json)
        };
        db.BillingForms.Add(form);
        await db.SaveChangesAsync(ct);
        await billingTx.CommitAsync(ct);
        return Results.Created($"/api/billing/{form.Id}", new { form.Id });
    }

    private static async Task<IResult> UpdateAsync(Guid id, BillingSaveRequest req, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        if (user.UserId is not { } userId) return Results.Unauthorized();
        var form = await AuthorizedAsync(id, db, user, true, ct);
        if (form.PublishedAtUtc is not null)
            return Results.Conflict(new { error = "Published forms cannot be edited. Create a new draft." });
        if (form.CaseId != (req.CaseId == Guid.Empty ? null : req.CaseId) ||
            form.TenantId != req.TenantId || form.LessorClientId != req.LessorClientId ||
            form.TemplateKey != req.TemplateKey)
            return Results.BadRequest(new { error = "Case, tenant and template cannot be changed after creation." });
        // An unissued standalone bill may be assigned to a portal recipient
        // later without requiring a case or recreating the whole document.
        if (!form.CaseId.HasValue && !form.TenantId.HasValue && form.RecipientUserId != req.RecipientUserId)
        {
            string? recipientName = null;
            if (req.RecipientUserId.HasValue)
            {
                var caseIds = db.Cases.VisibleTo(user).Select(c => c.Id);
                var recipient = await db.Users.AsNoTracking().Where(u => u.Id == req.RecipientUserId.Value && u.IsActive &&
                    (db.CaseClientAccesses.Any(a => a.UserId == u.Id && caseIds.Contains(a.CaseId)) ||
                     u.EmailConfirmed && req.RecipientEmail != null &&
                     u.NormalizedEmail == req.RecipientEmail.Trim().ToUpper() &&
                     db.Clients.Any(c => (user.IsAdmin || c.OwnerLawyerUserId == userId) &&
                         c.Email != null && c.Email.ToUpper() == req.RecipientEmail.Trim().ToUpper())) &&
                    db.UserRoles.Any(ur => ur.UserId == u.Id &&
                        db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Client)))
                    .Select(u => new { u.FullName }).FirstOrDefaultAsync(ct);
                if (recipient is null) return Results.BadRequest(new { error = "Select an existing authorized client portal account." });
                recipientName = recipient.FullName;
            }
            form.RecipientUserId = req.RecipientUserId;
            form.RecipientName = recipientName;
        }
        else if ((form.CaseId.HasValue || form.TenantId.HasValue) && req.RecipientUserId.HasValue)
            return Results.BadRequest(new { error = "Case and tenant forms cannot assign a separate recipient." });
        if (Validate(req, required: false) is null)
            return Results.BadRequest(new { error = "Invalid form fields." });
        form.FieldsJson = JsonSerializer.Serialize(req.Fields, Json);
        form.AmountJod = MoneyField(req.Fields);
        form.DueDate = DateField(req.Fields);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteAsync(Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        // Deliberately do not use VisibleForms here: case access can change after
        // a bill is issued, but its creator must still be able to archive their bill.
        // Never allow a different lawyer to delete another lawyer's financial record.
        if (user.UserId is not { } userId) return Results.Unauthorized();
        var isAdmin = user.IsAdmin;
        var form = await db.BillingForms.FirstOrDefaultAsync(f => f.Id == id &&
            (isAdmin || f.LawyerUserId == userId), ct);
        if (form is null) return Results.NotFound();

        // Soft-delete; global EF query filters remove it from all list and portal views.
        form.IsDeleted = true;
        form.UpdatedAtUtc = DateTime.UtcNow;
        form.UpdatedBy = userId;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> PublishAsync(Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var form = await AuthorizedAsync(id, db, user, true, ct);
        if (form.PublishedAtUtc is not null) return Results.Conflict(new { error = "This form is already published." });
        var request = new BillingSaveRequest(form.CaseId ?? Guid.Empty, form.TemplateKey, ParseFields(form.FieldsJson), form.TenantId, form.LessorClientId, form.RecipientUserId);
        // Empty template fields and the case reference are allowed. Supplied values
        // must still have safe length/type; otherwise the document is rejected.
        if (Validate(request, required: false) is null)
            return Results.BadRequest(new { error = "Some entered values have invalid formats." });
        if (form.AppliesToTenantBalance)
        {
            if (form.AmountJod is null or <= 0)
                return Results.BadRequest(new { error = "A rent payment receipt needs a positive amount in JOD." });
            // Publishing a cash receipt confirms the money was received.
            form.PaidAtUtc = DateTime.UtcNow;
            form.PaidByUserId = user.UserId;
        }
        form.PublishedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> EmailAsync(Guid id, AppDbContext db, ICurrentUser user, IConfiguration cfg, CancellationToken ct)
    {
        var form = await AuthorizedAsync(id, db, user, true, ct);
        if (form.PublishedAtUtc is null)
            return Results.BadRequest(new { error = "Publish the form before emailing it." });
        string? recipient;
        if (form.TenantId.HasValue)
        {
            // Deliver tenant form only after the tenant claimed a one-time portal invite.
            var portalId = form.Tenant?.PortalUserId;
            if (portalId is null)
                return Results.BadRequest(new { error = "Have the tenant claim their portal invitation before sending." });
            recipient = await db.Users.Where(u => u.Id == portalId && u.IsActive)
                .Select(u => u.Email).FirstOrDefaultAsync(ct);
            if (string.IsNullOrWhiteSpace(recipient) || !EmailValidation.IsValid(recipient))
                return Results.BadRequest(new { error = "The tenant's linked portal account has no valid email." });
        }
        else if (form.RecipientUserId.HasValue)
        {
            recipient = await db.Users.Where(u => u.Id == form.RecipientUserId.Value && u.IsActive)
                .Select(u => u.Email).FirstOrDefaultAsync(ct);
            if (string.IsNullOrWhiteSpace(recipient) || !EmailValidation.IsValid(recipient))
                return Results.BadRequest(new { error = "The selected client's portal account has no valid email." });
        }
        else if (form.CaseId.HasValue)
        {
            recipient = form.Case!.Client.Email?.Trim();
            if (string.IsNullOrWhiteSpace(recipient) || !EmailValidation.IsValid(recipient))
                return Results.BadRequest(new { error = "The case's client record needs a valid email." });
            // Require an explicit case permission matching the client record email.
            var normalized = recipient.ToUpperInvariant();
            var linked = await db.CaseClientAccesses.AnyAsync(a => a.CaseId == form.CaseId &&
                db.Users.Any(u => u.Id == a.UserId && u.NormalizedEmail == normalized && u.IsActive), ct);
            if (!linked)
                return Results.BadRequest(new { error = "Give the matching registered client account access to this case before emailing." });
        }

        else
            return Results.BadRequest(new { error = "Choose a client portal recipient or a related case before emailing this form." });

        var host = cfg["Smtp:Host"];
        var from = cfg["Smtp:From"];
        var portal = cfg["Billing:PortalBaseUrl"];
        if (string.IsNullOrWhiteSpace(host) || !int.TryParse(cfg["Smtp:Port"], out var port) || port <= 0 ||
            string.IsNullOrWhiteSpace(from) || !EmailValidation.IsValid(from) ||
            !Uri.TryCreate(portal, UriKind.Absolute, out var baseUrl) || baseUrl.Scheme != "https")
            return Results.Problem("Configure Smtp:Host, Smtp:Port, Smtp:From and HTTPS Billing:PortalBaseUrl before emailing.", statusCode: 503);
        var template = BillingTemplates.Find(form.TemplateKey)!;
        var fields = ParseFields(form.FieldsJson);
        string H(string? value) => WebUtility.HtmlEncode(value ?? "");
        var table = string.Join("", template.Fields.Where(f => fields.TryGetValue(f.Key, out var v) && !string.IsNullOrWhiteSpace(v))
            .Select(f => $"<tr><th style='text-align:left;padding:8px;border:1px solid #ddd'>{H(f.En)} / {H(f.Ar)}</th><td style='padding:8px;border:1px solid #ddd;white-space:pre-wrap'>{H(fields[f.Key])}</td></tr>"));
        var link = new Uri(baseUrl, $"billing/{form.Id}");
        using var msg = new MailMessage(from, recipient)
        {
            Subject = $"{template.En} / {template.Ar} — {form.Number}",
            IsBodyHtml = true,
            Body = $"<div style='font-family:Arial,sans-serif'><h2>{H(template.En)} / {H(template.Ar)}</h2>" +
                $"<p><b>Reference:</b> {H(form.Number)}<br/>" +
                (form.TenantId.HasValue
                    ? $"<b>Tenant:</b> {H(form.Tenant?.FullName)}<br/><b>Lessor:</b> {H(form.LessorClient?.FullName)}"
                    : form.CaseId.HasValue ? $"<b>Case:</b> {H(form.Case?.CaseNumber)}"
                    : $"<b>Client:</b> {H(form.RecipientName)}") + "</p>" +
                $"<table style='border-collapse:collapse'>{table}</table>" +
                $"<p>Access the original in your secure client portal: <a href='{H(link.ToString())}'>{H(link.ToString())}</a></p>" +
                "<p>يرجى الدخول إلى بوابة العميل للاطلاع على النسخة الأصلية.</p></div>"
        };
        using var smtp = new SmtpClient(host, port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
        if (!string.IsNullOrWhiteSpace(cfg["Smtp:Username"]))
            smtp.Credentials = new NetworkCredential(cfg["Smtp:Username"], cfg["Smtp:Password"]);
        try { await smtp.SendMailAsync(msg, ct); }
        catch (SmtpException) { return Results.Problem("Email delivery failed. Check SMTP settings and try again.", statusCode: 502); }
        form.EmailedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static decimal? MoneyField(Dictionary<string,string> fields) =>
        fields.TryGetValue("amount", out var raw) &&
        decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ? amount : null;
    private static DateOnly? DateField(Dictionary<string,string> fields) =>
        fields.TryGetValue("dueDate", out var raw) &&
        DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    private sealed record PaymentChangeRequest(bool Paid);

    private static async Task<IResult> ApplyReceiptAsync(Guid id, AppDbContext db,
        ICurrentUser user, CancellationToken ct)
    {
        // Historical receipts do not silently affect balances: staff chooses explicitly.
        var form = await AuthorizedAsync(id, db, user, true, ct);
        if (form.TenantId is null || form.TemplateKey != "CashReceipt" ||
            !form.PublishedAtUtc.HasValue || form.AmountJod is null or <= 0)
            return Results.BadRequest(new { error = "Choose a published tenant cash receipt with a positive amount." });
        if (form.AppliesToTenantBalance)
            return Results.Conflict(new { error = "This receipt already applies to the tenant balance." });
        form.AppliesToTenantBalance = true;
        form.PaidAtUtc ??= DateTime.UtcNow;
        form.PaidByUserId ??= user.UserId;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> SetPaymentAsync(Guid id, PaymentChangeRequest request, AppDbContext db,
        ICurrentUser user, CancellationToken ct)
    {
        var form = await AuthorizedAsync(id, db, user, true, ct);
        if (form.TemplateKey is not ("Invoice" or "CashReceipt" or "PaymentVoucher"))
            return Results.BadRequest(new { error = "Payment tracking is for monetary billing forms only." });
        if (!form.PublishedAtUtc.HasValue)
            return Results.BadRequest(new { error = "Publish the bill before changing its payment state." });
        if (form.AppliesToTenantBalance)
            return Results.Conflict(new { error = "This receipt is already linked to the tenant balance. Delete an incorrect receipt to reverse its credit." });
        if (request.Paid && form.TemplateKey == "Invoice" && form.TenantId.HasValue)
        {
            var ledger = await TenantPaymentLedger.LoadAsync(db, new[] { form.TenantId.Value }, ct);
            if (ledger.TryGetValue(form.TenantId.Value, out var balance) &&
                balance.RemainingByInvoice.TryGetValue(form.Id, out var remaining) &&
                remaining < Math.Max(0m, form.AmountJod ?? 0m))
                return Results.Conflict(new { error = "This invoice already has receipt payments. Record the remaining payment using a new Cash Receipt instead of marking the whole invoice paid." });
        }
        // An explicit staff action. This does not automatically send messages.
        form.PaidAtUtc = request.Paid ? form.PaidAtUtc ?? DateTime.UtcNow : null;
        form.PaidByUserId = request.Paid ? user.UserId : null;
        if (!request.Paid) form.SmsNotifiedAtUtc = null;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> SendPaymentSmsAsync(Guid id, AppDbContext db, ICurrentUser user,
        IConfiguration cfg, IHttpClientFactory factory, CancellationToken ct)
    {
        var form = await AuthorizedAsync(id, db, user, true, ct);
        if (!form.TenantId.HasValue || form.Tenant is null)
            return Results.BadRequest(new { error = "A paid tenant bill is required." });
        var paymentRecorded = form.PaidAtUtc.HasValue;
        if (!paymentRecorded && form.TemplateKey == "Invoice" && form.AmountJod > 0)
        {
            var ledger = await TenantPaymentLedger.LoadAsync(db, new[] { form.TenantId.Value }, ct);
            paymentRecorded = form.PublishedAtUtc.HasValue &&
                ledger.TryGetValue(form.TenantId.Value, out var balance) &&
                balance.RemainingByInvoice.TryGetValue(form.Id, out var remaining) && remaining == 0m;
        }
        if (!paymentRecorded)
            return Results.BadRequest(new { error = "A paid tenant bill is required." });
        if (!form.Tenant.SmsOptIn || form.Tenant.PortalUserId is null)
            return Results.BadRequest(new { error = "Tenant consent and linked portal account are required." });
        var phone = form.Tenant.Phone?.Trim();
        if (phone is null || !System.Text.RegularExpressions.Regex.IsMatch(phone, @"^\+[1-9][0-9]{7,14}$"))
            return Results.BadRequest(new { error = "Tenant phone must use E.164 format, e.g. +9627XXXXXXXX." });
        var sid = cfg["Twilio:AccountSid"]; var token = cfg["Twilio:AuthToken"]; var from = cfg["Twilio:From"];
        if (string.IsNullOrWhiteSpace(sid) || string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(from))
            return Results.BadRequest(new { error = "SMS provider is not configured. Payment status was not changed." });
        if (form.SmsNotifiedAtUtc.HasValue)
            return Results.Conflict(new { error = "A payment notification was already sent for this bill." });
        // Avoid financial or client identifiers in SMS; do not send an unauthenticated document link.
        using var req = new HttpRequestMessage(HttpMethod.Post,
            $"https://api.twilio.com/2010-04-01/Accounts/{Uri.EscapeDataString(sid)}/Messages.json");
        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(sid + ":" + token)));
        req.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["From"] = from, ["To"] = phone,
            ["Body"] = "Your payment was recorded. Sign in to your LawyerAssistant portal to view your bill. تم تسجيل الدفعة. يرجى الدخول إلى بوابة العميل."
        });
        try
        {
            using var response = await factory.CreateClient().SendAsync(req, ct);
            if (!response.IsSuccessStatusCode)
                return Results.Problem("SMS provider rejected the notification. The payment is still recorded.", statusCode: 502);
        }
        catch (HttpRequestException)
        {
            return Results.Problem("SMS provider is unavailable. The payment is still recorded.", statusCode: 502);
        }
        form.SmsNotifiedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static BillingTemplate? Validate(BillingSaveRequest req, bool required)
    {
        var template = BillingTemplates.Find(req.TemplateKey);
        if (template is null || req.Fields is null || req.Fields.Count > 50 || req.Fields.Keys.Except(template.Fields.Select(f => f.Key)).Any())
            return null;
        foreach (var field in template.Fields)
        {
            req.Fields.TryGetValue(field.Key, out var value);
            if (required && field.Required && string.IsNullOrWhiteSpace(value)) return null;
            if (value is { Length: > 4000 }) return null;
            if (field.Kind == "money" && !string.IsNullOrWhiteSpace(value) &&
                (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) || number < 0 || number > 100_000_000)) return null;
            if (field.Kind == "date" && !string.IsNullOrWhiteSpace(value) &&
                !DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)) return null;
        }
        return template;
    }

    private static async Task<BillingForm> AuthorizedAsync(Guid id, AppDbContext db, ICurrentUser user, bool write, CancellationToken ct)
    {
        var form = await WithParticipants(VisibleForms(db, user)).FirstOrDefaultAsync(f => f.Id == id, ct);
        if (form is null) throw new NotFoundException("Billing form not found.");
        if (write && (!user.IsStaff() ||
            !user.IsAdmin && form.LawyerUserId != user.UserId))
            throw new ForbiddenException("Only an authorized lawyer can manage this billing form.");
        return form;
    }

    private static BillingProfileDto ParseProfile(string? json)
    {
        try { return JsonSerializer.Deserialize<BillingProfileDto>(json ?? "{}", Json) ?? new(); }
        catch (JsonException) { return new(); }
    }
    private static Dictionary<string, string> ParseFields(string? json)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json ?? "{}", Json) ?? new(); }
        catch (JsonException) { return new(); }
    }
    private static TenantPaymentLedger.Balance? LedgerBalance(BillingForm f,
        Dictionary<Guid, TenantPaymentLedger.Balance> ledgers) =>
        f.TenantId.HasValue && ledgers.TryGetValue(f.TenantId.Value, out var balance) ? balance : null;

    private static BillingFormDto ToDto(BillingForm f, ICurrentUser user,
        TenantPaymentLedger.Balance? ledger) => new()
    {
        Id = f.Id, CaseId = f.CaseId ?? Guid.Empty, CaseNumber = f.Case?.CaseNumber ?? "",
        ClientName = f.TenantId.HasValue ? f.LessorClient?.FullName ?? "" : f.Case?.Client.FullName ?? f.RecipientName ?? "",
        TenantId = f.TenantId, TenantName = f.Tenant?.FullName ?? "", LessorClientId = f.LessorClientId,
        RecipientUserId = f.RecipientUserId,
        Number = f.Number, TemplateKey = f.TemplateKey,
        AmountJod = f.AmountJod, DueDate = f.DueDate, BillingPeriodStart = f.BillingPeriodStart,
        AppliesToTenantBalance = f.AppliesToTenantBalance,
        RemainingAmountJod = f.TemplateKey == "Invoice" && f.TenantId.HasValue &&
            f.PublishedAtUtc.HasValue && ledger?.RemainingByInvoice.ContainsKey(f.Id) == true
            ? ledger.RemainingByInvoice[f.Id] : null,
        AppliedAmountJod = f.TemplateKey == "Invoice" && f.TenantId.HasValue &&
            f.PublishedAtUtc.HasValue && ledger?.RemainingByInvoice.ContainsKey(f.Id) == true &&
            f.PaidAtUtc is null ? Math.Max(0m, f.AmountJod ?? 0m) - ledger.RemainingByInvoice[f.Id] : null,
        PaidAtUtc = f.PaidAtUtc, SmsNotifiedAtUtc = f.SmsNotifiedAtUtc,
        IsOverdue = f.PublishedAtUtc.HasValue && f.TemplateKey == "Invoice" &&
            (f.TenantId.HasValue ?
                ledger?.RemainingByInvoice.GetValueOrDefault(f.Id) > 0 :
                !f.PaidAtUtc.HasValue && f.AmountJod > 0) &&
            f.DueDate.HasValue && f.DueDate.Value < BillingNumbering.JordanToday(),
        CanDelete = user.IsStaff() && (user.IsAdmin || f.LawyerUserId == user.UserId), Fields = ParseFields(f.FieldsJson),
        Branding = ParseProfile(f.BrandingJson), Published = f.PublishedAtUtc is not null,
        CreatedAtUtc = f.CreatedAtUtc, PublishedAtUtc = f.PublishedAtUtc, EmailedAtUtc = f.EmailedAtUtc
    };
}
