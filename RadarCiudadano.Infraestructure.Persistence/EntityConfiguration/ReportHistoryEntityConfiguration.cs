using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RadarCiudadano.Core.Domain.Entities;

namespace RadarCiudadano.Infraestructure.Persistence.EntityConfiguration
{
    public class ReportHistoryConfiguration : IEntityTypeConfiguration<ReportHistory>
    {
        public void Configure(EntityTypeBuilder<ReportHistory> builder)
        {
            builder.ToTable("ReportHistories");

            builder.HasKey(rh => rh.Id);

            builder.Property(rh => rh.UserId)
                .HasMaxLength(450);

            builder.Property(rh => rh.ReportDate)
                .IsRequired();

            builder.Property(rh => rh.ActionPerformed)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(rh => rh.PreviousStatus);

            builder.Property(rh => rh.NewStatus);

            builder.Property(rh => rh.Observations)
                .HasMaxLength(1000);

            builder.HasIndex(rh => rh.ReportId);

            builder.Property(rh => rh.IpAddress)
                .HasMaxLength(45);

            builder.Property(rh => rh.IsPublicResponse)
                .IsRequired();

            builder.HasQueryFilter(rh => !rh.Report!.IsDeleted);
        }
    }
}