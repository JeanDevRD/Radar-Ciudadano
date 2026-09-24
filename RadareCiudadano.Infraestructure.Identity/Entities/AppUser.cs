using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace RadarCiudadano.Infraestructure.Identity.Entities
{
    public class AppUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public required string Name { get; set; }

        // NUEVO
        [StringLength(100)]
        public string? LastName { get; set; }

        public int? InstitucionId { get; set; } 

        public bool Status { get; set; } // true = Activo, false = Inactivo

    

    }
}
