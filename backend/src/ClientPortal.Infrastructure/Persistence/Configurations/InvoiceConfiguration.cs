using ClientPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClientPortal.Infrastructure.Persistence.Configurations;

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.Property(i => i.Number).HasMaxLength(32).IsRequired();
        builder.HasIndex(i => i.Number).IsUnique();

        builder.Property(i => i.ClientUserId).HasMaxLength(450).IsRequired();
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(i => i.Notes).HasMaxLength(2000);

        builder.HasIndex(i => i.ClientUserId);
        builder.HasIndex(i => i.ProjectId);

        // Computed; never persisted.
        builder.Ignore(i => i.Total);

        // Keep invoices even if a project is removed — they are financial records.
        builder.HasOne(i => i.Project)
            .WithMany()
            .HasForeignKey(i => i.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.Lines)
            .WithOne(l => l.Invoice!)
            .HasForeignKey(l => l.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class InvoiceLineItemConfiguration : IEntityTypeConfiguration<InvoiceLineItem>
{
    public void Configure(EntityTypeBuilder<InvoiceLineItem> builder)
    {
        builder.Property(l => l.Description).HasMaxLength(500).IsRequired();
        builder.Property(l => l.Quantity).HasPrecision(18, 2);
        builder.Property(l => l.UnitPrice).HasPrecision(18, 2);

        builder.Ignore(l => l.LineTotal);
    }
}
