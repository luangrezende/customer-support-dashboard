using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SupportDesk.Infrastructure.Persistence.Configurations;

internal sealed class SeedMarkerConfiguration : IEntityTypeConfiguration<SeedMarker>
{
    public void Configure(EntityTypeBuilder<SeedMarker> builder)
    {
        builder.ToTable("SeedMarkers");
        builder.HasKey(m => m.Name);
        builder.Property(m => m.Name).HasMaxLength(80);
    }
}
