using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.Catalogo.DTOs;

public class ProductoCreateDto
{
    [Range(1, long.MaxValue, ErrorMessage = "tienda_id debe ser mayor que cero.")]
    public long TiendaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "marca_id debe ser mayor que cero.")]
    public int? MarcaId { get; set; }

    [Required, MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(220)]
    [RegularExpression(CatalogoValidaciones.PatronSlug, ErrorMessage = CatalogoValidaciones.MensajeSlug)]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string DescripcionCorta { get; set; } = string.Empty;

    public string? DescripcionLarga { get; set; }

    [Required]
    [RegularExpression(CatalogoValidaciones.PatronTipoProducto, ErrorMessage = CatalogoValidaciones.MensajeTipoProducto)]
    public string TipoProducto { get; set; } = "FISICO";

    [Required]
    [RegularExpression(CatalogoValidaciones.PatronEstadoProducto, ErrorMessage = CatalogoValidaciones.MensajeEstadoProducto)]
    public string Estado { get; set; } = "BORRADOR";
}

public class ProductoUpdateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "marca_id debe ser mayor que cero.")]
    public int? MarcaId { get; set; }

    [Required, MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(220)]
    [RegularExpression(CatalogoValidaciones.PatronSlug, ErrorMessage = CatalogoValidaciones.MensajeSlug)]
    public string Slug { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string DescripcionCorta { get; set; } = string.Empty;

    public string? DescripcionLarga { get; set; }

    [Required]
    [RegularExpression(CatalogoValidaciones.PatronTipoProducto, ErrorMessage = CatalogoValidaciones.MensajeTipoProducto)]
    public string TipoProducto { get; set; } = "FISICO";

    [Required]
    [RegularExpression(CatalogoValidaciones.PatronEstadoProducto, ErrorMessage = CatalogoValidaciones.MensajeEstadoProducto)]
    public string Estado { get; set; } = "BORRADOR";
}

public class ProductoResponseDto
{
    public long ProductoId { get; set; }
    public long TiendaId { get; set; }
    public string? TiendaNombre { get; set; }
    public string? TiendaSlug { get; set; }
    public int? MarcaId { get; set; }
    public string? MarcaNombre { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string DescripcionCorta { get; set; } = string.Empty;
    public string? DescripcionLarga { get; set; }
    public string TipoProducto { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string? ImagenPortadaUrl { get; set; }
    public decimal? PrecioDesde { get; set; }
    public decimal? PrecioHasta { get; set; }
    public long? VarianteDefaultId { get; set; }
    public int StockTotalDisponible { get; set; }
    public DateTime CreadoEn { get; set; }
    public List<ProductoCategoriaResponseDto> Categorias { get; set; } = [];
    public List<ProductoImagenResponseDto> Imagenes { get; set; } = [];
    public List<ProductoVarianteResponseDto> Variantes { get; set; } = [];
}

public class ProductoCategoriaAsignarDto
{
    [Range(1, int.MaxValue, ErrorMessage = "categoria_id debe ser mayor que cero.")]
    public int CategoriaId { get; set; }

    public bool EsPrincipal { get; set; }
}

public class ProductoCategoriaUpdateDto
{
    public bool EsPrincipal { get; set; }
}

public class ProductoCategoriaResponseDto
{
    public long ProductoId { get; set; }
    public int CategoriaId { get; set; }
    public string CategoriaNombre { get; set; } = string.Empty;
    public bool EsPrincipal { get; set; }
}

public class ProductoImagenCreateDto
{
    [Range(1, long.MaxValue, ErrorMessage = "variante_id debe ser mayor que cero.")]
    public long? VarianteId { get; set; }

    [Required, MaxLength(500)]
    public string Url { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? TextoAlternativo { get; set; }

    [Range(0, short.MaxValue, ErrorMessage = "orden debe ser mayor o igual a 0.")]
    public short Orden { get; set; }

    public bool EsPortada { get; set; }
}

public class ProductoImagenUpdateDto
{
    [Range(1, long.MaxValue, ErrorMessage = "variante_id debe ser mayor que cero.")]
    public long? VarianteId { get; set; }

    [Required, MaxLength(500)]
    public string Url { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? TextoAlternativo { get; set; }

    [Range(0, short.MaxValue, ErrorMessage = "orden debe ser mayor o igual a 0.")]
    public short Orden { get; set; }

    public bool EsPortada { get; set; }
}

public class ProductoImagenResponseDto
{
    public long ImagenId { get; set; }
    public long ProductoId { get; set; }
    public long? VarianteId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? TextoAlternativo { get; set; }
    public short Orden { get; set; }
    public bool EsPortada { get; set; }
}