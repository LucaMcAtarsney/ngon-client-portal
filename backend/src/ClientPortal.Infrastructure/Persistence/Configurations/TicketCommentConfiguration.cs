using ClientPortal.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClientPortal.Infrastructure.Persistence.Configurations;

public class TicketCommentConfiguration : IEntityTypeConfiguration<TicketComment>
{
    public void Configure(EntityTypeBuilder<TicketComment> builder)
    {
        builder.Property(c => c.Body).HasMaxLength(4000).IsRequired();
        builder.Property(c => c.AuthorUserId).HasMaxLength(450).IsRequired();

        builder.HasIndex(c => c.TicketId);
    }
}
