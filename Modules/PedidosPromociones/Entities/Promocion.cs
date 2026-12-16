using Backend.Modules.EmpresasTiendas.Entities;

namespace Backend.Modules.PedidosPromociones.Entities;

public class Promocion
{
    public long PromocionId { get; set; }

    // TODO: Agregar FK hacia tiendas(tienda_id) ON DELETE CASCADE cuando se integre Módulo 2 (EmpresasTiendas)
    public long? TiendaId { get; set; }

    public string Nombre { get; set; } = string.Empty;
    public string? CodigoCupon { get; set; }
    public string TipoDescuento { get; set; } = string.Empty;
    public decimal ValorDescuento { get; set; }
    public decimal? MontoMinimoCompra { get; set; } = 0.00m;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public int? UsosMaximos { get; set; }
    public int UsosActuales { get; set; } = 0;
    public bool Activa { get; set; } = true;
    public Tienda? Tienda { get; set; }
    public ICollection<Pedido> Pedidos { get; set; } = [];
    public ICollection<PedidoEmpresa> PedidosEmpresas { get; set; } = [];
}
