using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Infraestructure.Persistence.EntityConfiguration
{
    public class IncidentConfiguration : IEntityTypeConfiguration<Incident>
    {
        public void Configure(EntityTypeBuilder<Incident> builder)
        {
            builder.ToTable("Incidents");

            builder.HasKey(i => i.Id);

            builder.Property(i => i.IncidentCode)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(i => i.Title)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(i => i.Status)
                .IsRequired();

            builder.Property(i => i.OpeningDate)
                .IsRequired();

            builder.HasIndex(i => i.IncidentCode)
                .IsUnique();

            builder.HasMany(i => i.Reports)
                .WithOne(r => r.Incident)
                .HasForeignKey(r => r.IncidentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}