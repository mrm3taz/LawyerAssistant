using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Cases;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Scheduling;
using LawyerAssistant.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Scheduling;

/// <summary>All schedule reads/writes use the same case-level access rules as the case pages.</summary>
public class ScheduleHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<List<ScheduleItemDto>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct)
    {
        if (fromUtc >= toUtc || (toUtc - fromUtc).TotalDays > 370)
            throw new BadRequestException("Choose a range of up to one year.");

        var caseIds = db.Cases.VisibleTo(user).Select(c => c.Id);
        var isStaff = user.IsStaff();
        var deadlines = await db.Deadlines.AsNoTracking()
            .Where(d => caseIds.Contains(d.CaseId) && d.DueAtUtc >= fromUtc && d.DueAtUtc < toUtc)
            .Select(d => new ScheduleItemDto(d.Id, d.CaseId, d.Case.CaseNumber, d.Case.Title,
                d.Title, d.DueAtUtc, null, "Deadline", d.IsCompleted, null))
            .ToListAsync(ct);

        var notes = await db.CaseNotes.AsNoTracking()
            .Where(n => caseIds.Contains(n.CaseId) && n.ScheduledForUtc >= fromUtc
                && n.ScheduledForUtc < toUtc && (isStaff || n.IsSharedWithClient))
            .Select(n => new ScheduleItemDto(n.Id, n.CaseId, n.Case.CaseNumber, n.Case.Title,
                n.Text, n.ScheduledForUtc!.Value, null, "Note", false, null))
            .ToListAsync(ct);

        var events = await db.CalendarEvents.AsNoTracking()
            .Where(e => e.CaseId != null && caseIds.Contains(e.CaseId.Value)
                && e.StartUtc < toUtc && e.EndUtc >= fromUtc)
            .Select(e => new ScheduleItemDto(e.Id, e.CaseId!.Value, e.Case!.CaseNumber, e.Case.Title,
                e.Title, e.StartUtc, e.EndUtc, e.Type.ToString(), false, e.Description))
            .ToListAsync(ct);

        return deadlines.Concat(notes).Concat(events)
            .OrderBy(i => i.StartsAtUtc).ThenBy(i => i.CaseNumber).ToList();
    }

    public async Task<Guid> AddDeadlineAsync(CreateDeadlineRequest req, CancellationToken ct)
    {
        EnsureStaff();
        await CaseAccess.GetAccessibleAsync(db, user, req.CaseId, ct);
        if (string.IsNullOrWhiteSpace(req.Title) || req.Title.Length > 300 ||
            req.DueAtUtc.Kind != DateTimeKind.Utc || req.ReminderDaysBefore is < 0 or > 90)
            throw new BadRequestException("Enter a title, UTC date and reminder (0–90 days).");

        var item = new Deadline { CaseId = req.CaseId, Title = req.Title.Trim(),
            DueAtUtc = req.DueAtUtc, ReminderDaysBefore = req.ReminderDaysBefore };
        db.Deadlines.Add(item);
        await db.SaveChangesAsync(ct);
        return item.Id;
    }

    public async Task<Guid> AddEventAsync(CreateCalendarEventRequest req, CancellationToken ct)
    {
        EnsureStaff();
        await CaseAccess.GetAccessibleAsync(db, user, req.CaseId, ct);
        if (string.IsNullOrWhiteSpace(req.Title) || req.Title.Length > 300 ||
            req.StartUtc.Kind != DateTimeKind.Utc || req.EndUtc.Kind != DateTimeKind.Utc ||
            req.EndUtc <= req.StartUtc || req.EndUtc - req.StartUtc > TimeSpan.FromDays(14) ||
            !Enum.TryParse<CalendarEventType>(req.Type, true, out var type) ||
            !Enum.IsDefined(type))
            throw new BadRequestException("Enter a valid title, UTC start/end dates and event type.");

        var item = new CalendarEvent { CaseId = req.CaseId, Title = req.Title.Trim(),
            Description = req.Description?.Trim(), Location = req.Location?.Trim(),
            Type = type, StartUtc = req.StartUtc, EndUtc = req.EndUtc };
        db.CalendarEvents.Add(item);
        await db.SaveChangesAsync(ct);
        return item.Id;
    }

    public async Task CompleteDeadlineAsync(Guid id, bool complete, CancellationToken ct)
    {
        EnsureStaff();
        var item = await db.Deadlines.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new NotFoundException("Deadline not found.");
        await CaseAccess.GetAccessibleAsync(db, user, item.CaseId, ct);
        item.IsCompleted = complete;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(string kind, Guid id, CancellationToken ct)
    {
        EnsureStaff();
        if (kind.Equals("Deadline", StringComparison.OrdinalIgnoreCase))
        {
            var deadline = await db.Deadlines.FirstOrDefaultAsync(d => d.Id == id, ct)
                ?? throw new NotFoundException("Deadline not found.");
            await CaseAccess.GetAccessibleAsync(db, user, deadline.CaseId, ct);
            db.Deadlines.Remove(deadline);
        }
        else if (Enum.TryParse<CalendarEventType>(kind, true, out _))
        {
            var entry = await db.CalendarEvents.FirstOrDefaultAsync(e => e.Id == id, ct)
                ?? throw new NotFoundException("Event not found.");
            if (entry.CaseId is not { } caseId)
                throw new NotFoundException("Event not found.");
            await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);
            db.CalendarEvents.Remove(entry);
        }
        else throw new BadRequestException("Unsupported scheduling item.");
        await db.SaveChangesAsync(ct);
    }

    private void EnsureStaff()
    {
        if (!user.IsStaff()) throw new ForbiddenException("Only lawyers can manage scheduling.");
    }
}
