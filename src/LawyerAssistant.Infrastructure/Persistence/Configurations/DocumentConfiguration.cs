using LawyerAssistant.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LawyerAssistant.Infrastructure.Persistence.Configurations;

public class LegalDocumentConfiguration : IEntityTypeConfiguration<LegalDocument>
{
    public void Configure(EntityTypeBuilder<LegalDocument> b)
    {
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.HasIndex(x => new { x.CaseId, x.Title });

        b.HasOne(x => x.Case).WithMany(c => c.Documents)
            .HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class DocumentVersionConfiguration : IEntityTypeConfiguration<DocumentVersion>
{
    public void Configure(EntityTypeBuilder<DocumentVersion> b)
    {
        b.Property(x => x.FileName).HasMaxLength(260).IsRequired();
        b.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        b.Property(x => x.StoragePath).HasMaxLength(500).IsRequired();

        b.HasIndex(x => new { x.LegalDocumentId, x.VersionNumber }).IsUnique();

        b.HasOne(x => x.LegalDocument).WithMany(d => d.Versions)
            .HasForeignKey(x => x.LegalDocumentId).OnDelete(DeleteBehavior.Restrict);
    }
}
