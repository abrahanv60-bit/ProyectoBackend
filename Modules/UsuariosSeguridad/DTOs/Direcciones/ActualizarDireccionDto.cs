using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.UsuariosSeguridad.DTOs.Direcciones;

public class ActualizarDireccionDto
{
    [Range(1, long.MaxValue, ErrorMessage = "El UsuarioId debe ser mayor a 0.")]
    public long? UsuarioId { get; set; }

    [StringLength(50, ErrorMessage = "El alias no puede exceder los 50 caracteres.")]
    public string? Alias { get; set; }

    [Required(ErrorMessage = "El código ISO de país es obligatorio.")]
    [StringLength(2, MinimumLength = 2, ErrorMessage = "El código ISO de país debe tener exactamente 2 caracteres.")]
    [RegularExpression("^[a-zA-Z]{2}$", ErrorMessage = "El código ISO de país debe consistir en 2 letras (ej. BO, AR, US).")]
    public string PaisIso { get; set; } = string.Empty;

    [Required(ErrorMessage = "El departamento o estado es obligatorio.")]
    [StringLength(100, ErrorMessage = "El departamento o estado no puede exceder los 100 caracteres.")]
    public string DepartamentoEstado { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ciudad es obligatoria.")]
    [StringLength(100, ErrorMessage = "La ciudad no puede exceder los 100 caracteres.")]
    public string Ciudad { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código postal es obligatorio.")]
    [StringLength(20, ErrorMessage = "El código postal no puede exceder los 20 caracteres.")]
    public string CodigoPostal { get; set; } = string.Empty;

    [Required(ErrorMessage = "La línea de dirección principal es obligatoria.")]
    [StringLength(200, ErrorMessage = "La línea de dirección 1 no puede exceder los 200 caracteres.")]
    public string LineaDireccion1 { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "La línea de dirección 2 no puede exceder los 200 caracteres.")]
    public string? LineaDireccion2 { get; set; }

    [StringLength(255, ErrorMessage = "La referencia no puede exceder los 255 caracteres.")]
    public string? Referencia { get; set; }

    [Range(typeof(decimal), "-90", "90", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "La latitud debe estar entre -90 y 90.")]
    public decimal? Latitud { get; set; }

    [Range(typeof(decimal), "-180", "180", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true, ErrorMessage = "La longitud debe estar entre -180 y 180.")]
    public decimal? Longitud { get; set; }

    public bool EsPrincipal { get; set; } = false;
}
