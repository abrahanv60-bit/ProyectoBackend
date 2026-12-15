using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.InventarioCompra.Entities;

public class Inventario
{
    public long InventarioId { get; set; }
    public long AlmacenId { get; set; }
    public long VarianteId { get; set; }
    public int StockDisponible { get; set; }
    public int StockReservado { get; set; }
    public int StockMinimo { get; set; }
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public Almacen Almacen { get; set; } = null!;
    public ProductoVariante Variante { get; set; } = null!;
    public ICollection<MovimientoInventario> Movimientos { get; set; } = [];
}
