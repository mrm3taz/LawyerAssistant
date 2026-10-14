using FluentValidation;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Domain.Cases;

namespace LawyerAssistant.Application.Cases;

public class AddNoteValidator : AbstractValidator<AddNoteRequest>
{
    public AddNoteValidator()
    {
        RuleFor(x => x.Text).NotEmpty().MaximumLength(8000);
        RuleFor(x => x.ScheduledForUtc).Must(d => d is null || d.Value.Kind == DateTimeKind.Utc)
            .WithMessage("Scheduled date must be UTC.");
    }
}

public class AddCaseNoteHandler(IAppDbContext db, ICurrentUser user, IUserDirectory directory)
{
    public async Task<CaseNoteDto> HandleAsync(Guid caseId, AddNoteRequest req, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only staff can add notes.");

        new AddNoteValidator().ValidateAndThrow(req);
        await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);

        var note = new CaseNote
        {
            CaseId = caseId,
            Text = req.Text.Trim(),
            IsSharedWithClient = req.ShareWithClient,
            ScheduledForUtc = req.ScheduledForUtc
        };
        db.CaseNotes.Add(note);
        await db.SaveChangesAsync(ct);

        var people = await directory.GetUsersAsync(
            user.UserId is { } uid ? new[] { uid } : Array.Empty<Guid>(), ct);
        var authorName = note.CreatedBy is { } a && people.TryGetValue(a, out var p) ? p.FullName : "-";

        return new CaseNoteDto(note.Id, note.Text, note.CreatedAtUtc, note.CreatedBy, authorName, note.IsSharedWithClient, note.ScheduledForUtc);
    }
}
