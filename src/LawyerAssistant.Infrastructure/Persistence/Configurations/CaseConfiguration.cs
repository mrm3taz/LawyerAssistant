using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LawyerAssistant.Infrastructure.Persistence.Configurations;

public class CaseConfiguration : IEntityTypeConfiguration<Case>
{
    public void Configure(EntityTypeBuilder<Case> b)
    {
        b.Property(x => x.CaseNumber).HasMaxLength(50).IsRequired();
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.Court).HasMaxLength(300);
        b.Property(x => x.CourtType).HasMaxLength(40);
        b.Property(x => x.Governorate).HasMaxLength(40);
        b.Property(x => x.CourtCode).HasMaxLength(60);
        b.Property(x => x.JudicialJurisdiction).HasMaxLength(150);
        b.Property(x => x.CourtRegister).HasMaxLength(150);
        b.Property(x => x.Description).HasMaxLength(4000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

        // The same number (for example 220/2025) can exist in different courts, but not twice in one court.
        // A soft-deleted case does not block reuse.
        b.HasIndex(x => new { x.CaseNumber, x.CourtCode }).IsUnique().HasFilter("\"IsDeleted\" = false");
        b.HasIndex(x => x.ResponsibleLawyerId);

        b.HasOne(x => x.Client).WithMany(c => c.Cases)
            .HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne<AppUser>().WithMany()
            .HasForeignKey(x => x.ResponsibleLawyerId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Notes).WithOne(n => n.Case)
            .HasForeignKey(n => n.CaseId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Deadlines).WithOne(d => d.Case)
            .HasForeignKey(d => d.CaseId).OnDelete(DeleteBehavior.Restrict);
    }
}
