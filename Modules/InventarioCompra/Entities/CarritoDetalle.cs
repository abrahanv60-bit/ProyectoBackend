using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.InventarioCompra.Entities;

public class CarritoDetalle
{
    public long CarritoDetalleId { get; set; }
    public long CarritoId { get; set; }
    public long VarianteId { get; set; }
    public int Cantidad { get; set; }
    public DateTime AgregadoEn { get; set; } = DateTime.UtcNow;

    public Carrito Carrito { get; set; } = null!;
    public ProductoVariante Variante { get; set; } = null!;
}
