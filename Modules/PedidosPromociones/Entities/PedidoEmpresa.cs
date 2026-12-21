using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.PagosEnvios.Entities;

namespace Backend.Modules.PedidosPromociones.Entities;

public class PedidoEmpresa
{
    public long PedidoEmpresaId { get; set; }
    public long PedidoId { get; set; }

    public long TiendaId { get; set; }

    public short EstadoId { get; set; }
    public long? PromocionTiendaId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; } = 0.00m;
    public decimal CostoEnvio { get; set; } = 0.00m;
    public decimal Impuestos { get; set; } = 0.00m;
    public decimal TotalSubpedido { get; set; }
    public decimal PorcentajeComisionAplicado { get; set; }
    public decimal MontoComision { get; set; }
    public decimal MontoNetoEmpresa { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public Pedido Pedido { get; set; } = null!;
    public EstadoPedido Estado { get; set; } = null!;
    public Promocion? PromocionTienda { get; set; }
    public Tienda Tienda { get; set; } = null!;
    public ICollection<PedidoDetalle> Detalles { get; set; } = [];
    public ICollection<HistorialPedido> HistorialPedidos { get; set; } = [];
    public ICollection<Envio> Envios { get; set; } = [];
}
