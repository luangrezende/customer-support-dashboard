using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupportDesk.Domain.Entities;

namespace SupportDesk.Infrastructure.Persistence.Configurations;

internal sealed class TicketEventConfiguration : IEntityTypeConfiguration<TicketEvent>
{
    public void Configure(EntityTypeBuilder<TicketEvent> builder)
    {
        builder.ToTable("TicketEvents");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Actor).HasMaxLength(80);
        builder.Property(e => e.Field).HasMaxLength(40);
        builder.Property(e => e.From).HasMaxLength(200);
        builder.Property(e => e.To).HasMaxLength(200);

        builder.HasIndex(e => e.TicketId);
    }
}
