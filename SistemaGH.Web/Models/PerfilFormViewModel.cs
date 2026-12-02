using System.ComponentModel.DataAnnotations;

namespace SistemaGH.Web.Models
{
    public class PerfilFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del perfil es obligatorio.")]
        [StringLength(60, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 60 caracteres.")]
        [RegularExpression(@"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ0-9\s\-]+$", ErrorMessage = "Solo se permiten letras, números, espacios y guiones.")]
        [Display(Name = "Nombre del Perfil / Rol")]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "La descripción debe tener entre 5 y 200 caracteres.")]
        [Display(Name = "Descripción de Responsabilidades")]
        public string Descripcion { get; set; } = string.Empty;

        public bool EsRolProtegido { get; set; }
    }
}