using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Cases;

/// <summary>Links a client user account to a case so the client can follow it.</summary>
public class CaseClientAccess : BaseEntity
{
    public Guid CaseId { get; set; }
    public Case Case { get; set; } = default!;
    public Guid UserId { get; set; }
}
