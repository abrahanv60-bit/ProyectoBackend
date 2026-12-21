using Backend.Modules.PagosEnvios.Entities;
using Backend.Modules.UsuariosSeguridad.Entities;

namespace Backend.Modules.PedidosPromociones.Entities;

public class Pedido
{
    public long PedidoId { get; set; }
    public string NumeroPedido { get; set; } = string.Empty;
    public long UsuarioId { get; set; }
    public short EstadoId { get; set; }
    public long? PromocionId { get; set; }
    public string DireccionEnvio { get; set; } = "{}";
    public string Moneda { get; set; } = "USD";
    public decimal Subtotal { get; set; }
    public decimal DescuentoTotal { get; set; } = 0.00m;
    public decimal CostoEnvioTotal { get; set; } = 0.00m;
    public decimal ImpuestosTotal { get; set; } = 0.00m;
    public decimal TotalGeneral { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public Usuario Usuario { get; set; } = null!;
    public EstadoPedido Estado { get; set; } = null!;
    public Promocion? Promocion { get; set; }
    public ICollection<PedidoEmpresa> PedidosEmpresas { get; set; } = [];
    public ICollection<HistorialPedido> HistorialPedidos { get; set; } = [];
    public ICollection<Pago> Pagos { get; set; } = [];
}
