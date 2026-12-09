using System;

namespace Backend.Models;

public class Almacen
{
    public long AlmacenId { get; set; }

    public long EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;

    public long? SucursalId { get; set; }
    public Sucursal? Sucursal { get; set; }

    public long DireccionId { get; set; }
    public Direccion Direccion { get; set; } = null!;

    public string Nombre { get; set; } = null!;
    public string CodigoAlmacen { get; set; } = null!;
    public bool Activo { get; set; } = true;

    // Restricción UQ(empresa_id, codigo_almacen) -> se configura en el DbContext

    // Cuando exista Inventario (otro módulo):
    // public ICollection<Inventario> Inventarios { get; set; } = new List<Inventario>();
}