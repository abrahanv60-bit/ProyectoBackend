namespace Backend.Modules.Catalogo.Entities;

public class ProductosImagenes
{
    public long ImagenId { get; set;}
    public long ProductoId { get; set; }
    public long? VarianteId { get; set; }
    public string Url { get; set; } = string.Empty;
    public string? TextoAlternativo { get; set; }
    public short Orden { get; set; }
    public bool EsPortada { get; set; }
    public Productos Productos { get; set; } = null!;
    public ProductoVariante? Variante { get; set; }
}