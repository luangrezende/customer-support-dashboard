using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Infrastructure.Persistence.Configurations;

internal sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Tickets");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Title).HasMaxLength(120);
        builder.Property(t => t.Description).HasMaxLength(4000);
        builder.Property(t => t.CustomerName).HasMaxLength(100);
        builder.Property(t => t.CustomerEmail).HasMaxLength(254);
        builder.Property(t => t.Assignee).HasMaxLength(80);

        // Lets a concurrent writer that slipped past the service-level version check fail instead of overwriting.
        builder.Property(t => t.Version).IsConcurrencyToken();

        builder.HasMany(t => t.Comments).WithOne().HasForeignKey(c => c.TicketId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(t => t.Events).WithOne().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(t => t.Status);
        builder.HasIndex(t => t.Priority);
        builder.HasIndex(t => t.Assignee);
        builder.HasIndex(t => t.CreatedAt);
        builder.HasIndex(t => t.DueAt);
        builder.HasIndex(t => t.AtRiskFrom);
        builder.HasIndex(t => t.ResolvedAt);
        builder.HasIndex(t => t.UpdatedAt);
    }
}
