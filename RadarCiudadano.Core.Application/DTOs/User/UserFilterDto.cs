namespace RadarCiudadano.Core.Application.DTOs.User
{
    public class UserFilterDto
    {
        public string? SearchTerm { get; set; }
        public string? Role { get; set; }
        public bool? Status { get; set; }
        public int? InstitucionId { get; set; }
    }
}
