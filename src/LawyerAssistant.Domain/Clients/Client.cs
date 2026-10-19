using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Clients;

public class Client : AuditableEntity
{
    // NULL legacy ownership is admin-only until an administrator assigns an owner.
    public Guid? OwnerLawyerUserId { get; set; }
    public string FullName { get; set; } = default!;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? NationalId { get; set; }
    public ClientType Type { get; set; }
    public List<Case> Cases { get; set; } = [];
}
