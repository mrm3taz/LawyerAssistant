using System.Text.RegularExpressions;
using FluentValidation;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Contracts.Courts;
using LawyerAssistant.Domain.Cases;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class CreateCaseValidator : AbstractValidator<CreateCaseRequest>
{
    private static readonly Regex NumberFormat = new(@"^\d{1,6}/\d{4}$", RegexOptions.Compiled);

    public CreateCaseValidator()
    {
        RuleFor(x => x.CaseNumber)
            .NotEmpty()
            .Must(IsValidNumber)
            .WithMessage("The case number must be written as number/year, for example 220/2025.");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.ClientId).NotEmpty();
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.JudicialJurisdiction).MaximumLength(150);
        RuleFor(x => x.CourtRegister).MaximumLength(150);
        RuleFor(x => x)
            .Must(r => CourtCatalog.IsValid(r.CourtType, r.Governorate, r.CourtCode))
            .WithMessage("Please choose a valid court type, governorate and court.");
    }

    /// <summary>number/year, where the year is four digits.</summary>
    public static bool IsValidNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !NumberFormat.IsMatch(value)) return false;
        var year = int.Parse(value[(value.IndexOf('/') + 1)..]);
        return year >= 1950 && year <= DateTime.UtcNow.Year + 1;
    }
}

public class CreateCaseHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<Guid> HandleAsync(CreateCaseRequest original, CancellationToken ct)
    {
        var req = original with { CaseNumber = original.CaseNumber?.Trim() ?? "" };
        new CreateCaseValidator().ValidateAndThrow(req);

        var court = CourtCatalog.FindCourt(req.CourtCode)!;

        if (!await db.Clients.AnyAsync(c => c.Id == req.ClientId &&
            (user.IsAdmin || c.OwnerLawyerUserId == user.UserId), ct))
            throw new NotFoundException("Client not found.");

        // The same number can exist in different courts, but not twice in the same court.
        if (await db.Cases.AnyAsync(c => c.CaseNumber == req.CaseNumber && c.CourtCode == req.CourtCode, ct))
            throw new ConflictException($"A case numbered '{req.CaseNumber}' already exists in {court.En}.");

        // Only admins may assign a case to another lawyer.
        if (req.LawyerId is not null && req.LawyerId != user.UserId && !user.IsAdmin)
            throw new ForbiddenException("Only an admin can assign a case to another lawyer.");

        var lawyerId = req.LawyerId ?? user.UserId
            ?? throw new ForbiddenException("No authenticated user.");

        var entity = new Case
        {
            CaseNumber = req.CaseNumber,
            Title = req.Title.Trim(),
            CourtType = court.TypeCode,
            Governorate = court.GovernorateCode,
            CourtCode = court.Code,
            Court = court.Ar,
            Description = req.Description?.Trim(),
            JudicialJurisdiction = req.JudicialJurisdiction?.Trim(),
            CourtRegister = req.CourtRegister?.Trim(),
            ClientId = req.ClientId,
            ResponsibleLawyerId = lawyerId,
            Status = CaseStatus.Open
        };

        db.Cases.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity.Id;
    }
}
