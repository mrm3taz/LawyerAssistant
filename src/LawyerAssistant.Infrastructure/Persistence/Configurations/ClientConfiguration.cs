using LawyerAssistant.Domain.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LawyerAssistant.Infrastructure.Persistence.Configurations;

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> b)
    {
        b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.Phone).HasMaxLength(50);
        b.Property(x => x.NationalId).HasMaxLength(50);
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);

        b.HasIndex(x => x.OwnerLawyerUserId);
        b.HasIndex(x => x.FullName);
        b.HasIndex(x => x.NationalId);
    }
}
