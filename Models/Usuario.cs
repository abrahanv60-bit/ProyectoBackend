using System;

namespace Backend.Models;

public class Usuario
{
    public long UsuarioId { get; set; }
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public string Nombres { get; set; } = null!;
    public string Apellidos { get; set; } = null!;
    public string? Telefono { get; set; }

    // CK: estado IN ('ACTIVO', 'INACTIVO', 'SUSPENDIDO')
    public string Estado { get; set; } = "ACTIVO";

    public bool EmailVerificado { get; set; } = false;
    public DateTime? UltimoAcceso { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    // Navegación
    public ICollection<Direccion> Direcciones { get; set; } = new List<Direccion>();
    public ICollection<EmpresaUsuario> EmpresasUsuarios { get; set; } = new List<EmpresaUsuario>();
    public ICollection<DocumentoEmpresa> DocumentosRevisados { get; set; } = new List<DocumentoEmpresa>();
}
