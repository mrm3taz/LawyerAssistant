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
        staff.MapPut("/profile", UpdateProfileAsync);
        staff.MapPost("/", CreateAsync);
        staff.MapPut("/{id:guid}", UpdateAsync);
        staff.MapPost("/{id:guid}/publish", PublishAsync);
        staff.MapPost("/{id:guid}/email", EmailAsync);
        staff.MapDelete("/{id:guid}", DeleteAsync);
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
            (f.CaseId.HasValue && allowedCases.Contains(f.CaseId.Value) ||
             f.TenantId.HasValue && (isAdmin ||
               isLawyer && f.LawyerUserId == userId ||
               isClient && f.Tenant!.PortalUserId == userId)));
    }

    private static IQueryable<BillingForm> WithParticipants(IQueryable<BillingForm> query) =>
        query.Include(f => f.Case).ThenInclude(c => c!.Client)
            .Include(f => f.Tenant).Include(f => f.LessorClient);

    private static async Task<IResult> ListAsync(Guid? tenantId, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var query = VisibleForms(db, user).AsNoTracking();
        if (tenantId.HasValue) query = query.Where(f => f.TenantId == tenantId);
        var forms = await WithParticipants(query).OrderByDescending(f => f.CreatedAtUtc).Take(300).ToListAsync(ct);
        return Results.Ok(forms.Select(f => ToDto(f, user)).ToList());
    }

    private static async Task<IResult> GetAsync(Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var form = await AuthorizedAsync(id, db, user, false, ct);
        return Results.Ok(ToDto(form, user));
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
        if (req.TenantId.HasValue)
        {
            if (req.CaseId != Guid.Empty || !req.LessorClientId.HasValue)
                return Results.BadRequest(new { error = "Tenant forms require a lessor client and no case number." });
            var lessorId = req.LessorClientId.Value;
            tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == req.TenantId &&
                (user.IsAdmin || t.LawyerUserId == userId), ct);
            if (tenant is null) return Results.NotFound();
            if (!await db.Clients.AnyAsync(c => c.Id == lessorId, ct))
                return Results.BadRequest(new { error = "Select an existing lessor client." });
        }
        else
        {
            if (req.CaseId == Guid.Empty || req.LessorClientId.HasValue)
                return Results.BadRequest(new { error = "Choose a valid case." });
            await CaseAccess.GetAccessibleAsync(db, user, req.CaseId, ct);
            caseId = req.CaseId;
        }

        var profile = await db.BillingProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.LawyerUserId == userId, ct);
        var form = new BillingForm
        {
            CaseId = caseId, TenantId = tenant?.Id, LessorClientId = req.LessorClientId,
            LawyerUserId = userId, TemplateKey = template.Key,
            Number = $"{template.Prefix}-{DateTime.UtcNow:yyyy}-{Guid.NewGuid():N}"[..(template.Prefix.Length + 18)].ToUpperInvariant(),
            FieldsJson = JsonSerializer.Serialize(req.Fields, Json),
            BrandingJson = JsonSerializer.Serialize(ParseProfile(profile?.SettingsJson), Json)
        };
        db.BillingForms.Add(form);
        await db.SaveChangesAsync(ct);
        return Results.Created($"/api/billing/{form.Id}", new { form.Id });
    }

    private static async Task<IResult> UpdateAsync(Guid id, BillingSaveRequest req, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var form = await AuthorizedAsync(id, db, user, true, ct);
        if (form.PublishedAtUtc is not null)
            return Results.Conflict(new { error = "Published forms cannot be edited. Create a new draft." });
        if (form.CaseId != (req.CaseId == Guid.Empty ? null : req.CaseId) ||
            form.TenantId != req.TenantId || form.LessorClientId != req.LessorClientId ||
            form.TemplateKey != req.TemplateKey)
            return Results.BadRequest(new { error = "Participants and template cannot be changed after creation." });
        if (Validate(req, required: false) is null)
            return Results.BadRequest(new { error = "Invalid form fields." });
        form.FieldsJson = JsonSerializer.Serialize(req.Fields, Json);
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
        var request = new BillingSaveRequest(form.CaseId ?? Guid.Empty, form.TemplateKey, ParseFields(form.FieldsJson), form.TenantId, form.LessorClientId);
        if (Validate(request, required: true) is null)
            return Results.BadRequest(new { error = "Complete all required fields before publishing." });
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
        else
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
                    : $"<b>Case:</b> {H(form.Case?.CaseNumber)}") + "</p>" +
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
            form.TenantId.HasValue && !user.IsAdmin && form.LawyerUserId != user.UserId))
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
    private static BillingFormDto ToDto(BillingForm f, ICurrentUser user) => new()
    {
        Id = f.Id, CaseId = f.CaseId ?? Guid.Empty, CaseNumber = f.Case?.CaseNumber ?? "",
        ClientName = f.TenantId.HasValue ? f.LessorClient?.FullName ?? "" : f.Case?.Client.FullName ?? "",
        TenantId = f.TenantId, TenantName = f.Tenant?.FullName ?? "", LessorClientId = f.LessorClientId,
        Number = f.Number, TemplateKey = f.TemplateKey, CanDelete = user.IsStaff() && (user.IsAdmin || f.LawyerUserId == user.UserId), Fields = ParseFields(f.FieldsJson),
        Branding = ParseProfile(f.BrandingJson), Published = f.PublishedAtUtc is not null,
        CreatedAtUtc = f.CreatedAtUtc, PublishedAtUtc = f.PublishedAtUtc, EmailedAtUtc = f.EmailedAtUtc
    };
}
