using Backend.Modules.PedidosPromociones.Entities;

namespace Backend.Modules.PagosEnvios.Entities;

public class Pago
{
    public long PagoId { get; set; }
    public long PedidoId { get; set; }
    public short MetodoPagoId { get; set; }
    public string? TransaccionExternaId { get; set; }
    public decimal Monto { get; set; }
    public string Moneda { get; set; } = string.Empty;
    public string EstadoPago { get; set; } = "PENDIENTE";
    public string? RespuestaPasarela { get; set; }
    public DateTime FechaPago { get; set; } = DateTime.UtcNow;

    public Pedido Pedido { get; set; } = null!;
    public MetodoPago MetodoPago { get; set; } = null!;
}
