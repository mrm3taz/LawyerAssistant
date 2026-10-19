using LawyerAssistant.Domain.Billing;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LawyerAssistant.Infrastructure.Persistence.Configurations;

public sealed class BillingFormConfiguration : IEntityTypeConfiguration<BillingForm>
{
    public void Configure(EntityTypeBuilder<BillingForm> b)
    {
        b.Property(x => x.Number).HasMaxLength(60).IsRequired();
        b.Property(x => x.AmountJod).HasPrecision(14, 2);
        // Automatic recurring periods are unique per tenant, including deleted forms.
        b.HasIndex(x => new { x.TenantId, x.BillingPeriodStart }).IsUnique()
            .HasFilter("\"TenantId\" IS NOT NULL AND \"BillingPeriodStart\" IS NOT NULL");
        b.Property(x => x.TemplateKey).HasMaxLength(50).IsRequired();
        b.Property(x => x.FieldsJson).HasColumnType("text").IsRequired();
        b.Property(x => x.BrandingJson).HasColumnType("text").IsRequired();
        b.HasIndex(x => x.Number).IsUnique();
        b.Property(x => x.RecipientName).HasMaxLength(256);
        b.HasIndex(x => x.RecipientUserId);
        b.HasOne<AppUser>().WithMany().HasForeignKey(x => x.RecipientUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CaseId, x.PublishedAtUtc });
        b.HasIndex(x => new { x.TenantId, x.PublishedAtUtc });
        b.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.LessorClient).WithMany().HasForeignKey(x => x.LessorClientId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Case).WithMany().HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class BillingProfileConfiguration : IEntityTypeConfiguration<BillingProfile>
{
    public void Configure(EntityTypeBuilder<BillingProfile> b)
    {
        b.Property(x => x.SettingsJson).HasColumnType("text").IsRequired();
        b.HasIndex(x => x.LawyerUserId).IsUnique();
    }
}
