using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.PagosEnvios.DTOs;

public class MetodoPagoCreateDto
{
    [Required, StringLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Proveedor { get; set; } = string.Empty;
}

public class MetodoPagoUpdateDto
{
    [Required, StringLength(80)]
    public string Nombre { get; set; } = string.Empty;

    [Required, StringLength(60)]
    public string Proveedor { get; set; } = string.Empty;

    public bool Activo { get; set; }
}

public record MetodoPagoResponseDto(
    short MetodoPagoId,
    string Codigo,
    string Nombre,
    string Proveedor,
    bool Activo
);
