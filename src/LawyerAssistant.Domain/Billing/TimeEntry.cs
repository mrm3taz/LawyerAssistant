using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Billing;

public class TimeEntry : AuditableEntity
{
    public Guid CaseId { get; set; }
    public Case Case { get; set; } = default!;
    public Guid UserId { get; set; }
    public DateOnly WorkDate { get; set; }
    public int Minutes { get; set; }
    public string Description { get; set; } = default!;
    public decimal HourlyRate { get; set; }
    public bool IsBilled { get; set; }

    public decimal Amount => Math.Round(Minutes / 60m * HourlyRate, 2);
}
