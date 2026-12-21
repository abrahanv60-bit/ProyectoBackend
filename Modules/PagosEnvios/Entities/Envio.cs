using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.PedidosPromociones.Entities;

namespace Backend.Modules.PagosEnvios.Entities;

public class Envio
{
    public long EnvioId { get; set; }
    public long PedidoEmpresaId { get; set; }
    public long? AlmacenOrigenId { get; set; }
    public string Transportadora { get; set; } = string.Empty;
    public string? NumeroGuia { get; set; }
    public string? UrlRastreo { get; set; }
    public decimal CostoEnvio { get; set; } = 0.00m;
    public string EstadoEnvio { get; set; } = "PENDIENTE";
    public DateTime? FechaDespacho { get; set; }
    public DateOnly? FechaEstimadaEntrega { get; set; }
    public DateTime? FechaEntregaReal { get; set; }

    public PedidoEmpresa PedidoEmpresa { get; set; } = null!;
    public Almacen? AlmacenOrigen { get; set; }
    public ICollection<SeguimientoEnvio> Seguimientos { get; set; } = [];
}
