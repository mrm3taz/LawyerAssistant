using LawyerAssistant.Domain.Clients;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Domain.Documents;
using LawyerAssistant.Domain.Scheduling;

namespace LawyerAssistant.Domain.Cases;

public class Case : AuditableEntity
{
    public string CaseNumber { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string? Court { get; set; }
    public string? Description { get; set; }
    public CaseStatus Status { get; set; } = CaseStatus.Open;

    public Guid ClientId { get; set; }
    public Client Client { get; set; } = default!;

    /// <summary>The lawyer who owns the case. Only this lawyer (and admins) can see it.</summary>
    public Guid ResponsibleLawyerId { get; set; }

    public List<CaseNote> Notes { get; set; } = [];
    public List<LegalDocument> Documents { get; set; } = [];
    public List<Deadline> Deadlines { get; set; } = [];

    /// <summary>Client user accounts that may view this case (read-only).</summary>
    public List<CaseClientAccess> ClientAccesses { get; set; } = [];
}
