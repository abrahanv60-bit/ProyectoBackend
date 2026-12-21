using Backend.Modules.EmpresasTiendas.Entities;

namespace Backend.Modules.Catalogo.Entities;

public class Productos
{
    public long ProductoId { get; set; }
    public long TiendaId { get; set; }
    public int? MarcaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string DescripcionCorta { get; set; } = string.Empty;
    public string? DescripcionLarga { get; set; }
    public string TipoProducto { get; set; } = "FISICO";
    public string Estado { get; set; } = "BORRADOR";
    public DateTime CreadoEn { get; set; }
    public Tienda Tienda { get; set; } = null!;
    public Marcas? Marca { get; set; }
    public ICollection<ProductosCategorias> ProductosCategorias { get; set; } = [];
    public ICollection<ProductosImagenes> ProductosImagenes { get; set; } = [];
    public ICollection<ProductoVariante> Variantes { get; set; } = [];
}