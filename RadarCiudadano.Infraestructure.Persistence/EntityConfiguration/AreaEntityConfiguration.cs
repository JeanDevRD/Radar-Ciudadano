using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Infraestructure.Persistence.EntityConfiguration
{
    public class AreaConfiguration : IEntityTypeConfiguration<Area>
    {
        public void Configure(EntityTypeBuilder<Area> builder)
        {
            builder.ToTable("Areas");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(a => a.IsActive)
                .IsRequired();

            builder.HasIndex(a => new { a.InstitutionId, a.Name })
                .IsUnique();

            builder.HasMany(a => a.Reports)
                .WithOne(r => r.Area)
                .HasForeignKey(r => r.AreaId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}