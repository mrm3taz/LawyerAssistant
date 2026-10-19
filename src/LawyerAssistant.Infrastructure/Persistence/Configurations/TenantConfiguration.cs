using LawyerAssistant.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LawyerAssistant.Infrastructure.Persistence.Configurations;

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> b)
    {
        b.Property(x => x.FullName).HasMaxLength(250).IsRequired();
        b.Property(x => x.Email).HasMaxLength(254);
        b.Property(x => x.Phone).HasMaxLength(50);
        b.Property(x => x.NationalId).HasMaxLength(100);
        b.Property(x => x.Address).HasMaxLength(1000);
        b.Property(x => x.InvitationHash).HasMaxLength(64);
        b.Property(x => x.RecurringAmountJod).HasPrecision(14, 2);
        b.HasIndex(x => x.LawyerUserId);
        b.HasIndex(x => x.PortalUserId);
    }
}
