using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Contracts.Common;
using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class AddCaseLawyerHandler(IAppDbContext db, ICurrentUser user, IUserDirectory directory)
{
    public async Task<CaseLawyerUserDto> HandleAsync(Guid caseId, AddCaseLawyerRequest req, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only lawyers can invite other lawyers.");

        if (!EmailValidation.IsValid(req.Email))
            throw new BadRequestException("Enter a valid lawyer email address.");

        var theCase = await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);
        CaseAccess.EnsureOwnerOrAdmin(theCase, user);

        var account = await directory.FindByEmailAsync(req.Email.Trim(), ct)
            ?? throw new NotFoundException("No account was found with this email.");

        if (!account.IsActive)
            throw new BadRequestException("This account is deactivated.");

        if (!account.Roles.Contains(Roles.Lawyer))
            throw new BadRequestException("This account is not a lawyer account.");

        if (account.Id == theCase.ResponsibleLawyerId)
            throw new ConflictException("This lawyer already owns the case.");

        if (await db.CaseLawyerAccesses.AnyAsync(a => a.CaseId == caseId && a.UserId == account.Id, ct))
            throw new ConflictException("This lawyer already has access to the case.");

        db.CaseLawyerAccesses.Add(new CaseLawyerAccess { CaseId = caseId, UserId = account.Id });
        await db.SaveChangesAsync(ct);

        return new CaseLawyerUserDto(account.Id, account.FullName, account.Email);
    }
}
