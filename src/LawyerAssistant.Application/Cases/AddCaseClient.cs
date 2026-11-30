using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Application.Common;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Contracts.Common;
using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Cases;

public class AddCaseClientHandler(IAppDbContext db, ICurrentUser user, IUserDirectory directory)
{
    public async Task<CaseClientUserDto> HandleAsync(Guid caseId, AddCaseClientRequest req, CancellationToken ct)
    {
        if (!user.IsStaff())
            throw new ForbiddenException("Only staff can give a client access to a case.");

        if (!EmailValidation.IsValid(req.Email))
            throw new BadRequestException("Enter a valid client email address.");

        await CaseAccess.GetAccessibleAsync(db, user, caseId, ct);

        var account = await directory.FindByEmailAsync(req.Email.Trim(), ct)
            ?? throw new NotFoundException(
                "No registered account was found with this email. Ask the client to create an account first.");

        if (!account.IsActive)
            throw new BadRequestException("This account is deactivated.");

        if (!account.Roles.Contains(Roles.Client))
            throw new BadRequestException("This account is not a Client account.");

        if (await db.CaseClientAccesses.AnyAsync(a => a.CaseId == caseId && a.UserId == account.Id, ct))
            throw new ConflictException("This client already has access to the case.");

        db.CaseClientAccesses.Add(new CaseClientAccess { CaseId = caseId, UserId = account.Id });
        await db.SaveChangesAsync(ct);

        return new CaseClientUserDto(account.Id, account.FullName, account.Email);
    }
}
