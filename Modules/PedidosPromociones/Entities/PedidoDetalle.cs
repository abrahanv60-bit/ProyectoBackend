using Backend.Modules.Catalogo.Entities;
using Backend.Modules.EmpresasTiendas.Entities;

namespace Backend.Modules.PedidosPromociones.Entities;

public class PedidoDetalle
{
    public long PedidoDetalleId { get; set; }
    public long PedidoEmpresaId { get; set; }

    public long VarianteId { get; set; }

    public long? AlmacenId { get; set; }

    public string NombreProducto { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal DescuentoLinea { get; set; } = 0.00m;
    public decimal ImpuestoLinea { get; set; } = 0.00m;
    public decimal SubtotalLinea { get; set; }

    public PedidoEmpresa PedidoEmpresa { get; set; } = null!;
    public ProductoVariante Variante { get; set; } = null!;
    public Almacen? Almacen { get; set; }
}
