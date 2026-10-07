using LawyerAssistant.Domain.Common;

namespace LawyerAssistant.Domain.Billing;

public class InvoiceLine : BaseEntity
{
    public Guid InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = default!;
    public string Description { get; set; } = default!;
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }

    public decimal Total => Math.Round(Quantity * UnitPrice, 2);
}
