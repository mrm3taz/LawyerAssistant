using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Cases;

/// <summary>Lets another lawyer view and edit a case that belongs to someone else.</summary>
public class CaseLawyerAccess : BaseEntity
{
    public Guid CaseId { get; set; }
    public Case Case { get; set; } = default!;
    public Guid UserId { get; set; }
}
