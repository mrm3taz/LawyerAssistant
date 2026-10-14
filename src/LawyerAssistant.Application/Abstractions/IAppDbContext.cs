using LawyerAssistant.Domain.Audit;
using LawyerAssistant.Domain.Billing;
using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Clients;
using LawyerAssistant.Domain.Documents;
using LawyerAssistant.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Client> Clients { get; }
    DbSet<Case> Cases { get; }
    DbSet<CaseNote> CaseNotes { get; }
    DbSet<CaseClientAccess> CaseClientAccesses { get; }
    DbSet<CaseLawyerAccess> CaseLawyerAccesses { get; }
    DbSet<LegalDocument> Documents { get; }
    DbSet<DocumentVersion> DocumentVersions { get; }
    DbSet<CalendarEvent> CalendarEvents { get; }
    DbSet<Deadline> Deadlines { get; }
    DbSet<TimeEntry> TimeEntries { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<InvoiceLine> InvoiceLines { get; }
    DbSet<Payment> Payments { get; }
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
