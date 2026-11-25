using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace RadarCiudadano.Infraestructure.Identity.Entities
{
    public class AppUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public required string Name { get; set; }

        [Required]
        [StringLength(100)]
        public required string LastName { get; set; }

        // Nullable: el Administrador General (MAP) no pertenece a ninguna institución.
        public int? InstitucionId { get; set; }

        public bool Status { get; set; } // true = Activo, false = Inactivo

        public string? PhotoUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

      
    }
}
