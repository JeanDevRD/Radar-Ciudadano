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
                .HasMaxLength(200);

            builder.Property(a => a.EntityName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(a => a.EntityId)
                .IsRequired(false)
                .HasMaxLength(50);

            builder.Property(a => a.Details)
                .HasMaxLength(500)
                .HasColumnType("text");

            builder.Property(a => a.IpAddress)
                .HasMaxLength(45);

            builder.Property(a => a.UserId)
                .HasMaxLength(450);


            builder.Property(a => a.InstitutionId)
                .HasMaxLength(450);
                
        }
    }
}
