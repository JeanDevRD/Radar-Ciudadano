using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Infraestructure.Persistence.EntityConfiguration
{
    public class InstitutionConfiguration : IEntityTypeConfiguration<Institution>
    {
        public void Configure(EntityTypeBuilder<Institution> builder)
        {
            builder.ToTable("Institutions");

            builder.HasKey(i => i.Id);

            builder.Property(i => i.Name)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(i => i.Acronym)
                .HasMaxLength(20);

            builder.Property(i => i.LogoUrl)
                .HasMaxLength(500);

            builder.Property(i => i.IsActive)
                .IsRequired();

            builder.Property(i => i.RegistrationDate)
                .IsRequired();

            builder.HasIndex(i => i.Name)
                .IsUnique();

            builder.HasMany(i => i.Areas)
                .WithOne(a => a.Institution)
                .HasForeignKey(a => a.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(i => i.Categories)
                .WithOne(c => c.Institution)
                .HasForeignKey(c => c.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(i => i.Incidents)
                .WithOne(inc => inc.Institution)
                .HasForeignKey(inc => inc.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(i => i.Reports)
                .WithOne(r => r.Institution)
                .HasForeignKey(r => r.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(i => i.SourceConfigurations)
                .WithOne(sc => sc.Institution)
                .HasForeignKey(sc => sc.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}