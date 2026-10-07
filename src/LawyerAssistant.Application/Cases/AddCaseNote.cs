using FluentValidation;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Domain.Cases;

namespace LawyerAssistant.Application.Cases;

public class AddNoteValidator : AbstractValidator<AddNoteRequest>
{
    public AddNoteValidator()
    {
        RuleFor(x => x.Text).NotEmpty().MaximumLength(8000);
    }
}

public class AddCaseNoteHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<CaseNoteDto> HandleAsync(Guid caseId, AddNoteRequest req, CancellationToken ct)
    {
        new AddNoteValidator().ValidateAndThrow(req);
        await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);

        var note = new CaseNote { CaseId = caseId, Text = req.Text.Trim() };
        db.CaseNotes.Add(note);
        await db.SaveChangesAsync(ct);

        return new CaseNoteDto(note.Id, note.Text, note.CreatedAtUtc, note.CreatedBy);
    }
}
