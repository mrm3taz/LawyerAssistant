using System.Text.RegularExpressions;
using LawyerAssistant.Contracts.Cases;

namespace LawyerAssistant.Web.Models;

public static class CaseStatuses
{
    public static readonly string[] All = ["Open", "InProgress", "OnHold", "Won", "Lost", "Settled", "Closed"];
}

/// <summary>Editable copy of a case used by the form dialog.</summary>
public class CaseForm
{
    private static readonly Regex DigitsOnly = new(@"^\d{1,6}$", RegexOptions.Compiled);
    private static readonly Regex YearOnly = new(@"^\d{4}$", RegexOptions.Compiled);

    public Guid? Id { get; set; }

    /// <summary>The full number/year, shown read-only when editing.</summary>
    public string CaseNumber { get; set; } = "";

    /// <summary>The number and the year are typed in two boxes when creating a case.</summary>
    public string NumberPart { get; set; } = "";
    public string YearPart { get; set; } = DateTime.Now.Year.ToString();

    public string Title { get; set; } = "";
    public Guid ClientId { get; set; }

    public string CourtType { get; set; } = "";
    public string Governorate { get; set; } = "";
    public string CourtCode { get; set; } = "";
    public string JudicialJurisdiction { get; set; } = "";
    public string CourtRegister { get; set; } = "";

    /// <summary>Court text from before the catalog existed. Shown for information only.</summary>
    public string? LegacyCourt { get; set; }

    public string? Description { get; set; }
    public string Status { get; set; } = "Open";

    /// <summary>Guid.Empty means "me" when creating, "unchanged" when editing.</summary>
    public Guid LawyerId { get; set; }

    private Guid? LawyerOrNull => LawyerId == Guid.Empty ? null : LawyerId;

    public string BuildCaseNumber() => $"{NumberPart.Trim()}/{YearPart.Trim()}";

    public bool HasValidNumber() =>
        DigitsOnly.IsMatch(NumberPart.Trim()) && YearOnly.IsMatch(YearPart.Trim());

    public CreateCaseRequest ToCreateRequest() =>
        new(BuildCaseNumber(), Title.Trim(), ClientId, CourtType, Governorate, CourtCode, Description, LawyerOrNull,
            NullIfEmpty(JudicialJurisdiction), NullIfEmpty(CourtRegister));

    public UpdateCaseRequest ToUpdateRequest() =>
        new(Title.Trim(), Description, Status,
            NullIfEmpty(CourtType), NullIfEmpty(Governorate), NullIfEmpty(CourtCode), LawyerOrNull,
            NullIfEmpty(JudicialJurisdiction), NullIfEmpty(CourtRegister));

    private static string? NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;

    public static CaseForm From(CaseDetailsDto d) => new()
    {
        Id = d.Id,
        CaseNumber = d.CaseNumber,
        Title = d.Title,
        ClientId = d.ClientId,
        CourtType = d.CourtType ?? "",
        Governorate = d.Governorate ?? "",
        CourtCode = d.CourtCode ?? "",
        JudicialJurisdiction = d.JudicialJurisdiction ?? "",
        CourtRegister = d.CourtRegister ?? "",
        LegacyCourt = d.Court,
        Description = d.Description,
        Status = d.Status,
        LawyerId = d.ResponsibleLawyerId
    };
}
