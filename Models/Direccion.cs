using System;

namespace Backend.Models;

public class Direccion
{
    public long DireccionId { get; set; }

    // Nullable: una dirección puede pertenecer a un usuario o no (ej. dirección de sucursal/almacén)
    public long? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public string? Alias { get; set; }
    public string PaisIso { get; set; } = null!; // CHAR(2)
    public string DepartamentoEstado { get; set; } = null!;
    public string Ciudad { get; set; } = null!;
    public string CodigoPostal { get; set; } = null!;
    public string LineaDireccion1 { get; set; } = null!;
    public string? LineaDireccion2 { get; set; }
    public string? Referencia { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public bool EsPrincipal { get; set; } = false;

    // Navegación
    public ICollection<Sucursal> Sucursales { get; set; } = new List<Sucursal>();
    public ICollection<Almacen> Almacenes { get; set; } = new List<Almacen>();
}
