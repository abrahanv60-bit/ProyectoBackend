using System;

namespace Backend.Models;

public class EmpresaUsuario
{
    public long EmpresaUsuarioId { get; set; }

    public long EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;

    public long UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public int RolId { get; set; }
    public Rol Rol { get; set; } = null!;

    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    // Restricción UQ(empresa_id, usuario_id) -> se configura en el DbContext
}
