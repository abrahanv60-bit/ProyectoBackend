namespace Backend.Modules.Catalogo.Entities;

public class ProductoVariante
{
    public long VarianteId { get; set; }
    public long ProductoId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? CodigoBarras { get; set; }
    public decimal Precio { get; set; }
    public decimal? PrecioComparacion { get; set; }
    public decimal? PesoKg { get; set; }
    public bool EsDefault { get; set; }
    public bool Activa { get; set; } = true;

    public Productos Producto { get; set; } = null!;
    public ICollection<VariantesAtributo> VariantesAtributos { get; set; } = [];
}
