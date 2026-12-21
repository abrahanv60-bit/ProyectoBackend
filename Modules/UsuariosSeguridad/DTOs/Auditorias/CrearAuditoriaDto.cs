using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.UsuariosSeguridad.DTOs.Auditorias;

public class CrearAuditoriaDto
{
    [Range(1, long.MaxValue, ErrorMessage = "El UsuarioId debe ser mayor a 0.")]
    public long? UsuarioId { get; set; }

    [Required(ErrorMessage = "La tabla afectada es obligatoria.")]
    [StringLength(60, ErrorMessage = "La tabla afectada no puede exceder los 60 caracteres.")]
    public string TablaAfectada { get; set; } = string.Empty;

    [Required(ErrorMessage = "El identificador del registro afectado es obligatorio.")]
    [StringLength(60, ErrorMessage = "El RegistroId no puede exceder los 60 caracteres.")]
    public string RegistroId { get; set; } = string.Empty;

    [Required(ErrorMessage = "La acción es obligatoria.")]
    [StringLength(15, ErrorMessage = "La acción no puede exceder los 15 caracteres.")]
    public string Accion { get; set; } = string.Empty;

    public string? DatosAnteriores { get; set; }

    public string? DatosNuevos { get; set; }

    [StringLength(45, ErrorMessage = "La IP de origen no puede exceder los 45 caracteres.")]
    public string? IpOrigen { get; set; }

    [StringLength(255, ErrorMessage = "El UserAgent no puede exceder los 255 caracteres.")]
    public string? UserAgent { get; set; }
}
