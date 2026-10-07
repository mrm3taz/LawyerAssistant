using FluentValidation;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Domain.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class CreateCaseValidator : AbstractValidator<CreateCaseRequest>
{
    public CreateCaseValidator()
    {
        RuleFor(x => x.CaseNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.ClientId).NotEmpty();
        RuleFor(x => x.Court).MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(4000);
    }
}

public class CreateCaseHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<Guid> HandleAsync(CreateCaseRequest req, CancellationToken ct)
    {
        new CreateCaseValidator().ValidateAndThrow(req);

        var number = req.CaseNumber.Trim();

        if (!await db.Clients.AnyAsync(c => c.Id == req.ClientId, ct))
            throw new NotFoundException("Client not found.");

        if (await db.Cases.AnyAsync(c => c.CaseNumber == number, ct))
            throw new ConflictException($"A case with number '{number}' already exists.");

        // Only admins may assign a case to another lawyer.
        if (req.LawyerId is not null && req.LawyerId != user.UserId && !user.IsAdmin)
            throw new ForbiddenException("Only an admin can assign a case to another lawyer.");

        var lawyerId = req.LawyerId ?? user.UserId
            ?? throw new ForbiddenException("No authenticated user.");

        var entity = new Case
        {
            CaseNumber = number,
            Title = req.Title.Trim(),
            Court = req.Court?.Trim(),
            Description = req.Description?.Trim(),
            ClientId = req.ClientId,
            ResponsibleLawyerId = lawyerId,
            Status = CaseStatus.Open
        };

        db.Cases.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity.Id;
    }
}
