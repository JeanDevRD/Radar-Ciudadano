using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Infraestructure.Persistence.EntityConfiguration
{
    public class SourceConfigurationConfiguration : IEntityTypeConfiguration<SourceConfiguration>
    {
        public void Configure(EntityTypeBuilder<SourceConfiguration> builder)
        {
            builder.ToTable("SourceConfigurations");

            builder.HasKey(sc => sc.Id);

            builder.Property(sc => sc.SourceType)
                .IsRequired();

            builder.Property(sc => sc.ExtractionFrequencyMinutes)
                .IsRequired();

            builder.Property(sc => sc.ParametersJson)
                .HasColumnType("jsonb");

            builder.Property(sc => sc.LastExecution);

            builder.Property(sc => sc.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(src => src.IsActive)
                .IsRequired()
                .HasDefaultValue(true);
        }
    }
}