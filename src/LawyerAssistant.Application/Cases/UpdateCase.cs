using FluentValidation;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Contracts.Courts;
using LawyerAssistant.Domain.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class UpdateCaseValidator : AbstractValidator<UpdateCaseRequest>
{
    public UpdateCaseValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.JudicialJurisdiction).MaximumLength(150);
        RuleFor(x => x.CourtRegister).MaximumLength(150);
        RuleFor(x => x.Status)
            .Must(s => Enum.TryParse<CaseStatus>(s, ignoreCase: true, out _))
            .WithMessage("Invalid case status.");
        RuleFor(x => x)
            .Must(r => string.IsNullOrWhiteSpace(r.CourtCode)
                       || CourtCatalog.IsValid(r.CourtType, r.Governorate, r.CourtCode))
            .WithMessage("The selected court type, governorate and court do not match.");
    }
}

public class UpdateCaseHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid id, UpdateCaseRequest req, CancellationToken ct)
    {
        new UpdateCaseValidator().ValidateAndThrow(req);

        // Owners, invited lawyers and admins can edit; everyone else gets "not found".
        var entity = await db.Cases.VisibleTo(user).FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Case not found.");

        if (req.LawyerId is { } lawyerId && lawyerId != entity.ResponsibleLawyerId)
        {
            if (!user.IsAdmin)
                throw new ForbiddenException("Only an admin can reassign a case.");
            entity.ResponsibleLawyerId = lawyerId;
        }

        entity.Title = req.Title.Trim();
        entity.Description = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();
        entity.JudicialJurisdiction = string.IsNullOrWhiteSpace(req.JudicialJurisdiction) ? null : req.JudicialJurisdiction.Trim();
        entity.CourtRegister = string.IsNullOrWhiteSpace(req.CourtRegister) ? null : req.CourtRegister.Trim();
        entity.Status = Enum.Parse<CaseStatus>(req.Status, ignoreCase: true);

        if (!string.IsNullOrWhiteSpace(req.CourtCode))
        {
            var court = CourtCatalog.FindCourt(req.CourtCode)!;
            entity.CourtType = court.TypeCode;
            entity.Governorate = court.GovernorateCode;
            entity.CourtCode = court.Code;
            entity.Court = court.Ar;
        }

        await db.SaveChangesAsync(ct);
    }
}
