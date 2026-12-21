using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.Catalogo.DTOs;

public class ProductoVarianteCreateDto
{
    [Range(1, long.MaxValue, ErrorMessage = "producto_id debe ser mayor que cero.")]
    public long ProductoId { get; set; }

    [Required, MaxLength(60)]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? CodigoBarras { get; set; }

    [Range(typeof(decimal), "0", "9999999999.99", ErrorMessage = "precio debe ser mayor o igual a 0.")]
    public decimal Precio { get; set; }

    [Range(typeof(decimal), "0", "9999999999.99", ErrorMessage = "precio_comparacion debe ser mayor o igual a 0.")]
    public decimal? PrecioComparacion { get; set; }

    [Range(typeof(decimal), "0", "99999.999", ErrorMessage = "peso_kg debe ser mayor o igual a 0.")]
    public decimal? PesoKg { get; set; }

    public bool EsDefault { get; set; }
    public bool Activa { get; set; } = true;
}

public class ProductoVarianteUpdateDto
{
    [Required, MaxLength(60)]
    public string Sku { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? CodigoBarras { get; set; }

    [Range(typeof(decimal), "0", "9999999999.99", ErrorMessage = "precio debe ser mayor o igual a 0.")]
    public decimal Precio { get; set; }

    [Range(typeof(decimal), "0", "9999999999.99", ErrorMessage = "precio_comparacion debe ser mayor o igual a 0.")]
    public decimal? PrecioComparacion { get; set; }

    [Range(typeof(decimal), "0", "99999.999", ErrorMessage = "peso_kg debe ser mayor o igual a 0.")]
    public decimal? PesoKg { get; set; }

    public bool EsDefault { get; set; }
    public bool Activa { get; set; } = true;
}

public class ProductoVarianteResponseDto
{
    public long VarianteId { get; set; }
    public long ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? CodigoBarras { get; set; }
    public decimal Precio { get; set; }
    public decimal? PrecioComparacion { get; set; }
    public decimal? PesoKg { get; set; }
    public bool EsDefault { get; set; }
    public bool Activa { get; set; }
    public int StockDisponible { get; set; }
    public List<VarianteAtributoResponseDto> Atributos { get; set; } = [];
}
