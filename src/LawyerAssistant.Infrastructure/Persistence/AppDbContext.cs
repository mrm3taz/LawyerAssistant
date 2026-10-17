using System.Linq.Expressions;
using LawyerAssistant.Application.Abstractions;
using LawyerAssistant.Domain.Audit;
using LawyerAssistant.Domain.Billing;
using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Domain.Clients;
using LawyerAssistant.Domain.Common;
using LawyerAssistant.Domain.Documents;
using LawyerAssistant.Domain.Scheduling;
using LawyerAssistant.Domain.Tenants;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LawyerAssistant.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options), IAppDbContext
{
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Case> Cases => Set<Case>();
    public DbSet<CaseNote> CaseNotes => Set<CaseNote>();
    public DbSet<CaseClientAccess> CaseClientAccesses => Set<CaseClientAccess>();
    public DbSet<CaseLawyerAccess> CaseLawyerAccesses => Set<CaseLawyerAccess>();
    public DbSet<LegalDocument> Documents => Set<LegalDocument>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<Deadline> Deadlines => Set<Deadline>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<BillingForm> BillingForms => Set<BillingForm>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<BillingProfile> BillingProfiles => Set<BillingProfile>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);   // required for Identity tables
        b.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        var entityTypes = b.Model.GetEntityTypes()
            .Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType))
            .Select(t => t.ClrType)
            .ToList();

        foreach (var clrType in entityTypes)
        {
            // Ids are created in code (Guid.NewGuid), so EF must always treat new rows as INSERTs.
            b.Entity(clrType).Property(nameof(BaseEntity.Id)).ValueGeneratedNever();

            // Soft delete: deleted rows are hidden from every query automatically.
            var p = Expression.Parameter(clrType, "e");
            var isNotDeleted = Expression.Equal(
                Expression.Property(p, nameof(BaseEntity.IsDeleted)),
                Expression.Constant(false));
            b.Entity(clrType).HasQueryFilter(Expression.Lambda(isNotDeleted, p));
        }
    }
}
