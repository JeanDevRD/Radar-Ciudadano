
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class UserViewModel
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "Ingresa el nombre.")]
        [StringLength(100, ErrorMessage = "El nombre no puede pasar de {1} caracteres.")]
        [RegularExpression(@"^\D+$", ErrorMessage = "El nombre no puede contener números.")]
        [Display(Name = "Nombre")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el apellido.")]
        [StringLength(100, ErrorMessage = "El apellido no puede pasar de {1} caracteres.")]
        [RegularExpression(@"^\D+$", ErrorMessage = "El apellido no puede contener números.")]
        [Display(Name = "Apellido")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el correo electrónico.")]
        [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
        [StringLength(200, ErrorMessage = "El correo no puede pasar de {1} caracteres.")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ingresa el nombre de usuario.")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "El usuario debe tener entre {2} y {1} caracteres.")]
        [RegularExpression(@"^[A-Za-z0-9\-._@+]+$", ErrorMessage = "Solo se permiten letras, números y - . _ @ +")]
        [Display(Name = "Nombre de usuario")]
        public string UserName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Escribe un teléfono válido.")]
        [StringLength(20, ErrorMessage = "El teléfono no puede pasar de {1} caracteres.")]
        [Display(Name = "Teléfono")]
        public string? Phone { get; set; }

        public string? PhotoUrl { get; set; }

        [Display(Name = "Foto de perfil")]
        public IFormFile? PhotoFile { get; set; }

        public string? Password { get; set; }
        public string? ConfirmPassword { get; set; }

        [Required(ErrorMessage = "Selecciona un rol.")]
        [Display(Name = "Rol")]
        public string Role { get; set; } = string.Empty;

        public int? InstitucionId { get; set; }

        public bool Status { get; set; }
        public bool IsVerified { get; set; }
    }
}
