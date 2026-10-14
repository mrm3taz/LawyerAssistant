using LawyerAssistant.Contracts.Cases;

namespace LawyerAssistant.Contracts.Dashboard;

public record StatusCountDto(string Status, int Count);

public record UpcomingDeadlineDto(Guid Id, Guid CaseId, string CaseNumber, string Title, DateTime DueAtUtc);

public record DashboardDto(
    int TotalClients,
    int TotalCases,
    int ActiveCases,
    int UpcomingTotal,
    List<StatusCountDto> CasesByStatus,
    List<CaseListItemDto> RecentCases,
    List<UpcomingDeadlineDto> UpcomingDeadlines);
