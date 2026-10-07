using LawyerAssistant.Domain.Billing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LawyerAssistant.Infrastructure.Persistence.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.Property(x => x.Number).HasMaxLength(50).IsRequired();
        b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(x => x.Number).IsUnique().HasFilter("\"IsDeleted\" = false");

        b.HasOne(x => x.Client).WithMany()
            .HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Case).WithMany()
            .HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Lines).WithOne(l => l.Invoice)
            .HasForeignKey(l => l.InvoiceId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Payments).WithOne(p => p.Invoice)
            .HasForeignKey(p => p.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> b)
    {
        b.Property(x => x.Description).HasMaxLength(500).IsRequired();
        b.Property(x => x.Quantity).HasPrecision(18, 2);
        b.Property(x => x.UnitPrice).HasPrecision(18, 2);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.Method).HasMaxLength(50).IsRequired();
        b.Property(x => x.Reference).HasMaxLength(100);
    }
}

public class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
{
    public void Configure(EntityTypeBuilder<TimeEntry> b)
    {
        b.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        b.Property(x => x.HourlyRate).HasPrecision(18, 2);
        b.HasIndex(x => new { x.CaseId, x.WorkDate });

        b.HasOne(x => x.Case).WithMany()
            .HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Restrict);
    }
}
