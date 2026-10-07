using LawyerAssistant.Contracts.Cases;

namespace LawyerAssistant.Web.Models;

public static class CaseStatuses
{
    public static readonly string[] All = ["Open", "InProgress", "OnHold", "Won", "Lost", "Settled", "Closed"];
}

/// <summary>Editable copy of a case used by the form dialog.</summary>
public class CaseForm
{
    public Guid? Id { get; set; }
    public string CaseNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public Guid ClientId { get; set; }
    public string? Court { get; set; }
    public string? Description { get; set; }
    public string Status { get; set; } = "Open";

    /// <summary>Guid.Empty means "me" when creating, "unchanged" when editing.</summary>
    public Guid LawyerId { get; set; }

    private Guid? LawyerOrNull => LawyerId == Guid.Empty ? null : LawyerId;

    public CreateCaseRequest ToCreateRequest() =>
        new(CaseNumber.Trim(), Title.Trim(), ClientId, Court, Description, LawyerOrNull);

    public UpdateCaseRequest ToUpdateRequest() =>
        new(Title.Trim(), Court, Description, Status, LawyerOrNull);

    public static CaseForm From(CaseDetailsDto d) => new()
    {
        Id = d.Id, CaseNumber = d.CaseNumber, Title = d.Title, ClientId = d.ClientId,
        Court = d.Court, Description = d.Description, Status = d.Status, LawyerId = d.ResponsibleLawyerId
    };
}
