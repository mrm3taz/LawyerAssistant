using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Billing;

public class Payment : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = default!;
    public decimal Amount { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
    public string Method { get; set; } = "BankTransfer";
    public string? Reference { get; set; }
}
