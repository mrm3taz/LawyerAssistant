using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Clients;
using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Billing;

public class Invoice : AuditableEntity
{
    public string Number { get; set; } = default!;
    public Guid ClientId { get; set; }
    public Client Client { get; set; } = default!;
    public Guid? CaseId { get; set; }
    public Case? Case { get; set; }

    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public string Currency { get; set; } = "USD";
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    public List<InvoiceLine> Lines { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];

    public decimal Total => Lines.Sum(l => l.Total);
    public decimal AmountPaid => Payments.Sum(p => p.Amount);
    public decimal Balance => Total - AmountPaid;
}

public enum InvoiceStatus
{
    Draft,
    Sent,
    PartiallyPaid,
    Paid,
    Overdue,
    Cancelled
}
