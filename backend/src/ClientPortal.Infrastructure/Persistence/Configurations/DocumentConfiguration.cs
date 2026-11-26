using ClientPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClientPortal.Infrastructure.Persistence.Configurations;

public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.Property(d => d.FileName).HasMaxLength(260).IsRequired();
        builder.Property(d => d.ContentType).HasMaxLength(127);
        builder.Property(d => d.StorageKey).HasMaxLength(1024).IsRequired();
        builder.Property(d => d.UploadedByUserId).HasMaxLength(450).IsRequired();

        builder.HasIndex(d => d.ProjectId);
    }
}
