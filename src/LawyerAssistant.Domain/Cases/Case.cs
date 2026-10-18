using LawyerAssistant.Domain.Clients;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Domain.Documents;
using LawyerAssistant.Domain.Scheduling;

namespace LawyerAssistant.Domain.Cases;

public class Case : AuditableEntity
{
    /// <summary>Written as number/year, for example 220/2025.</summary>
    public string CaseNumber { get; set; } = default!;
    public string Title { get; set; } = default!;

    /// <summary>Display name of the court. Filled from the court catalog, or free text on older cases.</summary>
    public string? Court { get; set; }

    /// <summary>Codes from the court catalog (see CourtCatalog in the Contracts project).</summary>
    public string? CourtType { get; set; }
    public string? Governorate { get; set; }
    public string? CourtCode { get; set; }

    /// <summary>Judicial jurisdiction (الاختصاص القضائي), for Ministry of Justice case search.</summary>
    public string? JudicialJurisdiction { get; set; }

    /// <summary>Ministry of Justice register designation (السجل) as entered by the lawyer.</summary>
    public string? CourtRegister { get; set; }

    public string? Description { get; set; }
    public CaseStatus Status { get; set; } = CaseStatus.Open;

    public Guid ClientId { get; set; }
    public Client Client { get; set; } = default!;

    /// <summary>The lawyer who owns the case.</summary>
    public Guid ResponsibleLawyerId { get; set; }

    public List<CaseNote> Notes { get; set; } = [];
    public List<LegalDocument> Documents { get; set; } = [];
    public List<Deadline> Deadlines { get; set; } = [];

    /// <summary>Client accounts that may view this case (read-only).</summary>
    public List<CaseClientAccess> ClientAccesses { get; set; } = [];

    /// <summary>Other lawyers the owner invited to view and edit this case.</summary>
    public List<CaseLawyerAccess> LawyerAccesses { get; set; } = [];
}
