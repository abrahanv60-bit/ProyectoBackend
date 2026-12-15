using Backend.Modules.Catalogo.Entities;
using Backend.Modules.PedidosPromociones.Entities;

namespace Backend.Modules.EmpresasTiendas.Entities;

public class Tienda
{
    public long TiendaId { get; set; }
    public long EmpresaId { get; set; }
    public long? SucursalPrincipalId { get; set; }
    public string NombreTienda { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? LogoUrl { get; set; }
    public string? BannerUrl { get; set; }
    public string MonedaDefecto { get; set; } = "USD";
    public string ZonaHoraria { get; set; } = "UTC";
    public string? PoliticaDevoluciones { get; set; }
    public int TiempoPreparacionHoras { get; set; } = 24;
    public decimal CalificacionPromedio { get; set; } = 0.00m;
    public string Estado { get; set; } = "ACTIVA";
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public Empresa Empresa { get; set; } = null!;
    public Sucursal? SucursalPrincipal { get; set; }
    public ICollection<Productos> Productos { get; set; } = [];
    public ICollection<Promocion> Promociones { get; set; } = [];
    public ICollection<PedidoEmpresa> PedidosEmpresas { get; set; } = [];
}