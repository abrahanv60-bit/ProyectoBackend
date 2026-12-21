using Backend.Modules.UsuariosSeguridad.Entities;

namespace Backend.Modules.InventarioCompra.Entities;

public class Carrito
{
    public long CarritoId { get; set; }
    public long? UsuarioId { get; set; }
    public string? TokenSesion { get; set; }
    public CarritoEstados Estado { get; set; } = CarritoEstados.ACTIVO;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public Usuario? Usuario { get; set; }
    public ICollection<CarritoDetalle> Detalles { get; set; } = [];
}