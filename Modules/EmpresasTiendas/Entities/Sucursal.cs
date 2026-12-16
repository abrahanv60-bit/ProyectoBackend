using Backend.Modules.UsuariosSeguridad.Entities;

namespace Backend.Modules.EmpresasTiendas.Entities;

public class Sucursal
{
    public long SucursalId { get; set; }

    public long EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;

    public long DireccionId { get; set; }
    public Direccion Direccion { get; set; } = null!;

    public string Nombre { get; set; } = string.Empty;
    public string CodigoSucursal { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public bool Activa { get; set; } = true;

    public ICollection<Tienda> Tienda { get; set; } = [];
    public ICollection<Almacen> Almacenes { get; set; } = [];
}