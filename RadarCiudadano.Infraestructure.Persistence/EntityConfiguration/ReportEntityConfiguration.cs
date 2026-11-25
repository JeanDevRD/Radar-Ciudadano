using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Infraestructure.Persistence.EntityConfiguration
{
    public class ReportConfiguration : IEntityTypeConfiguration<Report>
    {
        public void Configure(EntityTypeBuilder<Report> builder)
        {
            builder.ToTable("Reports");

            builder.HasKey(r => r.Id);

            builder.Property(r => r.TrackingCode)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(r => r.ExternalId)
                .HasMaxLength(200);

            builder.Property(r => r.Subject)
                .HasMaxLength(250);

            builder.Property(r => r.SourceChannel)
                .IsRequired();

            builder.Property(r => r.OriginalComment)
                .IsRequired()
                .HasMaxLength(4000);

            builder.Property(r => r.Sentiment);

            builder.Property(r => r.Priority);

            builder.Property(r => r.AiSummary)
                .HasMaxLength(1000);

            builder.Property(r => r.Keywords)
                .HasMaxLength(500);

            builder.Property(r => r.Status)
                .IsRequired();

            builder.Property(r => r.IsAnonymous)
                .IsRequired();

            builder.Property(r => r.ContactEmail)
                .HasMaxLength(200);

            builder.Property(r => r.RegistrationDate)
                .IsRequired();


            builder.Property(r => r.AssignedUserId)
                .HasMaxLength(450); 

            builder.Property(r => r.IsDeleted)
                .IsRequired()
                .HasDefaultValue(false);

            builder.Property(r => r.SourceUrl)
                .HasMaxLength(500);

            builder.Property(r => r.AttachmentFileName)
                .HasMaxLength(300);

            builder.Property(r => r.AttachmentStoredFileName)
                .HasMaxLength(100);

            builder.Property(r => r.AttachmentContentType)
                .HasMaxLength(100);

            builder.HasIndex(r => r.TrackingCode)
                .IsUnique();

            builder.HasOne(r => r.Institution)
                .WithMany(i => i.Reports)
                .HasForeignKey(r => r.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

     
            builder.HasOne(r => r.Area)
                .WithMany(a => a.Reports)
                .HasForeignKey(r => r.AreaId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.Category)
                .WithMany(c => c.Reports)
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.Incident)
                .WithMany(inc => inc.Reports)
                .HasForeignKey(r => r.IncidentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(r => r.ReportHistories)
                .WithOne(rh => rh.Report)
                .HasForeignKey(rh => rh.ReportId)
                .OnDelete(DeleteBehavior.Cascade);

            // filtro global: todo Where/Select/Include sobre Report
            // excluye automáticamente los borrados lógicamente. Para verlos
            // a propósito (ej. un reporte de auditoría), usar
            // .IgnoreQueryFilters() explícitamente en esa consulta.
            builder.HasQueryFilter(r => !r.IsDeleted);

            builder.HasOne<Incident>()
                 .WithMany()
                 .HasForeignKey(r => r.SuggestedIncidentId)
                 .OnDelete(DeleteBehavior.Restrict);
        }
    }
}