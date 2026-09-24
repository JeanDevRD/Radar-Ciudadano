using Microsoft.EntityFrameworkCore;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Infraestructure.Persistence.EntityConfiguration
{
    public class AuditLogEntityConfiguration : IEntityTypeConfiguration<AuditLog>
    { 
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<AuditLog> builder)
        {
            builder.ToTable("AuditLogs");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Action)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(a => a.EntityName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(a => a.EntityId)
                .IsRequired(false);

            builder.Property(a => a.Details)
                .IsRequired(false)
                .HasMaxLength(500);

            builder.Property(a => a.IpAddress)
                .IsRequired(false)
                .HasMaxLength(45);

            builder.Property(a => a.UserId)
                .IsRequired(false);

            builder.Property(a => a.InstitutionId)
                .IsRequired(false);
        }
    }
}
