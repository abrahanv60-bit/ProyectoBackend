using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.Catalogo.DTOs;

public class VarianteAtributoCreateDto
{
    [Range(1, long.MaxValue, ErrorMessage = "variante_id debe ser mayor que cero.")]
    public long VarianteId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "atributo_id debe ser mayor que cero.")]
    public int AtributoId { get; set; }

    [Required, MaxLength(100)]
    public string Valor { get; set; } = string.Empty;
}

public class VarianteAtributoUpdateDto
{
    [Required, MaxLength(100)]
    public string Valor { get; set; } = string.Empty;
}

public class VarianteAtributoAsignarDto
{
    [Range(1, int.MaxValue, ErrorMessage = "atributo_id debe ser mayor que cero.")]
    public int AtributoId { get; set; }

    [Required, MaxLength(100)]
    public string Valor { get; set; } = string.Empty;
}

public class VarianteAtributoResponseDto
{
    public long VarianteId { get; set; }
    public int AtributoId { get; set; }
    public string Valor { get; set; } = string.Empty;
    public string AtributoNombre { get; set; } = string.Empty;
    public string TipoDato { get; set; } = string.Empty;
    public string? UnidadMedida { get; set; }
}
