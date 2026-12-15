using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.Catalogo.DTOs;

public class AtributoCreateDto
{
    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    [RegularExpression("^(TEXTO|NUMERO|COLOR_HEX)$", ErrorMessage = "tipo_dato debe ser TEXTO, NUMERO o COLOR_HEX.")]
    public string TipoDato { get; set; } = "TEXTO";

    [MaxLength(20)]
    public string? UnidadMedida { get; set; }
}

public class AtributoUpdateDto
{
    [Required, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    [RegularExpression("^(TEXTO|NUMERO|COLOR_HEX)$", ErrorMessage = "tipo_dato debe ser TEXTO, NUMERO o COLOR_HEX.")]
    public string TipoDato { get; set; } = "TEXTO";

    [MaxLength(20)]
    public string? UnidadMedida { get; set; }
}

public class AtributoResponseDto
{
    public int AtributoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string TipoDato { get; set; } = string.Empty;
    public string? UnidadMedida { get; set; }
}
