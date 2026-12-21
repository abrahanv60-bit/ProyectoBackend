using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.EmpresasTiendas.DTOs.Tiendas;

// Campos que se pueden enviar tanto al crear como al actualizar.
public abstract class TiendaDatosDto
{
    public long? SucursalPrincipalId { get; set; }

    [Required, MaxLength(120)]
    public string NombreTienda { get; set; } = string.Empty;

    [Required, MaxLength(140)]
    [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "El slug solo admite minúsculas, números y guiones.")]
    public string Slug { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    [MaxLength(500)]
    public string? BannerUrl { get; set; }

    [Required, StringLength(3, MinimumLength = 3)]
    public string MonedaDefecto { get; set; } = "USD";

    [Required, MaxLength(50)]
    public string ZonaHoraria { get; set; } = "UTC";

    public string? PoliticaDevoluciones { get; set; }

    [Range(0, int.MaxValue)]
    public int TiempoPreparacionHoras { get; set; } = 24;
}

public class CrearTiendaDto : TiendaDatosDto
{
    [Range(1, long.MaxValue)]
    public long EmpresaId { get; set; }
}

public class ActualizarTiendaDto : TiendaDatosDto
{
    [Required, RegularExpression("^(ACTIVA|PAUSADA|CERRADA)$")]
    public string Estado { get; set; } = "ACTIVA";
}

public record TiendaResponseDto(
    long TiendaId,
    long EmpresaId,
    long? SucursalPrincipalId,
    string NombreTienda,
    string Slug,
    string? Descripcion,
    string? LogoUrl,
    string? BannerUrl,
    string MonedaDefecto,
    string ZonaHoraria,
    string? PoliticaDevoluciones,
    int TiempoPreparacionHoras,
    decimal CalificacionPromedio,
    string Estado,
    DateTime CreadoEn);