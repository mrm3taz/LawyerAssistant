using FluentValidation;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Contracts.Clients;
using LawyerAssistant.Contracts.Common;
using LawyerAssistant.Domain.Clients;

namespace LawyerAssistant.Application.Clients;

public class CreateClientValidator : AbstractValidator<CreateClientRequest>
{
    public CreateClientValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).Must(EmailValidation.IsValid).WithMessage("Enter a valid email address (name@example.com).").MaximumLength(254)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.NationalId).MaximumLength(50);
        RuleFor(x => x.Type)
            .Must(t => Enum.TryParse<ClientType>(t, ignoreCase: true, out _))
            .WithMessage("Type must be 'Individual' or 'Company'.");
    }
}

public class CreateClientHandler(IAppDbContext db, ICurrentUser user)
{
    public async Task<Guid> HandleAsync(CreateClientRequest req, CancellationToken ct)
    {
        new CreateClientValidator().ValidateAndThrow(req);

        if (user.UserId is null) throw new LawyerAssistant.Application.Common.ForbiddenException("Sign in to create clients.");
        var client = new Client
        {
            OwnerLawyerUserId = user.IsAdmin ? null : user.UserId,
            FullName = req.FullName.Trim(),
            Email = string.IsNullOrWhiteSpace(req.Email) ? null : req.Email.Trim(),
            Phone = req.Phone?.Trim(),
            NationalId = req.NationalId?.Trim(),
            Type = Enum.Parse<ClientType>(req.Type, ignoreCase: true)
        };

        db.Clients.Add(client);
        await db.SaveChangesAsync(ct);
        return client.Id;
    }
}
