using Backend.Modules.Catalogo.Entities;
using Backend.Modules.UsuariosSeguridad.Entities;

namespace Backend.Modules.InventarioCompra.Entities;

public class ListaDeseo
{
    public long ListaDeseoId { get; set; }
    public long UsuarioId { get; set; }
    public long VarianteId { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public Usuario Usuario { get; set; } = null!;
    public ProductoVariante Variante { get; set; } = null!;
}
