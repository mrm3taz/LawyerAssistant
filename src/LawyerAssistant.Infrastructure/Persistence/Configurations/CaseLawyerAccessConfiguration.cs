using LawyerAssistant.Domain.Cases;
using LawyerAssistant.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LawyerAssistant.Infrastructure.Persistence.Configurations;

public class CaseLawyerAccessConfiguration : IEntityTypeConfiguration<CaseLawyerAccess>
{
    public void Configure(EntityTypeBuilder<CaseLawyerAccess> b)
    {
        // One active invitation per case and lawyer. A removed (soft-deleted) one does not block re-adding.
        b.HasIndex(x => new { x.CaseId, x.UserId }).IsUnique().HasFilter("\"IsDeleted\" = false");
        b.HasIndex(x => x.UserId);

        b.HasOne(x => x.Case).WithMany(c => c.LawyerAccesses)
            .HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne<AppUser>().WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
