using Microsoft.EntityFrameworkCore;
using RadarCiudadano.Core.Domain.Entities;
using System.Reflection;

namespace RadarCiudadano.Infraestructure.Persistence.Context
{
    public class RadarCiudadanoContext : DbContext
    {
        public RadarCiudadanoContext(DbContextOptions<RadarCiudadanoContext> options) : base(options)
        {
        }

        public DbSet<Area> Areas { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Incident> Incidents { get; set; }
        public DbSet<Institution> Institutions { get; set; }
        public DbSet<Report> Reports { get; set; }
        public DbSet<ReportHistory> ReportsHistory { get; set; }
        public DbSet<SourceConfiguration> SourceConfigurations { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        }
    }
}
