using System.Linq.Expressions;
using LawyerAssistant.Contracts.Cases;
using LawyerAssistant.Domain.Cases;

namespace LawyerAssistant.Application.Cases;

/// <summary>Query projection shared by every handler that returns case list items.</summary>
public record CaseRow(
    Guid Id,
    string CaseNumber,
    string Title,
    CaseStatus Status,
    Guid ClientId,
    string ClientName,
    string? Court,
    string? CourtCode,
    Guid ResponsibleLawyerId,
    DateTime CreatedAtUtc)
{
    public static Expression<Func<Case, CaseRow>> Projection => c => new CaseRow(
        c.Id, c.CaseNumber, c.Title, c.Status, c.ClientId, c.Client.FullName,
        c.Court, c.CourtCode, c.ResponsibleLawyerId, c.CreatedAtUtc);

    public CaseListItemDto ToDto() => new(
        Id, CaseNumber, Title, Status.ToString(), ClientId, ClientName,
        Court, CourtCode, ResponsibleLawyerId, CreatedAtUtc);
}
