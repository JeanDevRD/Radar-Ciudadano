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
        public  required string LastName { get; set; }
        public int? InstitucionId { get; set; }   
        public int? AreaId { get; set; }        
        public bool IsActive { get; set; }
        public string? PhotoUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}
