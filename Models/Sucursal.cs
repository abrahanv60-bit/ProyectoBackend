using System;

namespace Backend.Models;

public class Sucursal
{
    public long SucursalId { get; set; }

    public long EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;

    public long DireccionId { get; set; }
    public Direccion Direccion { get; set; } = null!;

    public string Nombre { get; set; } = null!;
    public string CodigoSucursal { get; set; } = null!;
    public string? Telefono { get; set; }
    public bool Activa { get; set; } = true;

    // Navegación
    public ICollection<Almacen> Almacenes { get; set; } = new List<Almacen>();

    // Cuando exista Tienda, esta FK vive en la tabla Tiendas (sucursal_principal_id),
    // no aquí, así que no necesita navegación inversa obligatoria.

    // Restricción UQ(empresa_id, codigo_sucursal) -> se configura en el DbContext
}
