namespace LawyerAssistant.Domain.Common;

/// <summary>Entity that also records who last changed it.</summary>
public abstract class AuditableEntity : BaseEntity
{
    public Guid? UpdatedBy { get; set; }
}
