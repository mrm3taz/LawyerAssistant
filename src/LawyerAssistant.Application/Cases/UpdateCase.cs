using FluentValidation;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Domain.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class UpdateCaseValidator : AbstractValidator<UpdateCaseRequest>
{
    public UpdateCaseValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Court).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Status)
            .Must(s => Enum.TryParse<CaseStatus>(s, ignoreCase: true, out _))
            .WithMessage("Invalid case status.");
    }
}

public class UpdateCaseHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task HandleAsync(Guid id, UpdateCaseRequest req, CancellationToken ct)
    {
        new UpdateCaseValidator().ValidateAndThrow(req);

        var entity = await db.Cases.VisibleTo(user).FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Case not found.");

        if (req.LawyerId is { } lawyerId && lawyerId != entity.ResponsibleLawyerId)
        {
            if (!user.IsAdmin)
                throw new ForbiddenException("Only an admin can reassign a case.");
            entity.ResponsibleLawyerId = lawyerId;
        }

        entity.Title = req.Title.Trim();
        entity.Court = string.IsNullOrWhiteSpace(req.Court) ? null : req.Court.Trim();
        entity.Description = string.IsNullOrWhiteSpace(req.Description) ? null : req.Description.Trim();
        entity.Status = Enum.Parse<CaseStatus>(req.Status, ignoreCase: true);

        await db.SaveChangesAsync(ct);
    }
}
