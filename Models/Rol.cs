using System;

namespace Backend.Models;

public class Rol
{
    public int RolId { get; set; }
    public string Nombre { get; set; } = null!;

    // CK: ambito IN ('PLATAFORMA', 'EMPRESA')
    public string Ambito { get; set; } = null!;

    public string Descripcion { get; set; } = null!;

    // Navegación
    public ICollection<EmpresaUsuario> EmpresasUsuarios { get; set; } = new List<EmpresaUsuario>();
}
