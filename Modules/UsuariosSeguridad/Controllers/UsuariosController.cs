using Backend.Data;
using Backend.Modules.PedidosPromociones.Services;
using Backend.Modules.UsuariosSeguridad.DTOs.Usuarios;
using Backend.Modules.UsuariosSeguridad.DTOs.UsuariosRoles;
using Backend.Modules.UsuariosSeguridad.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.UsuariosSeguridad.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsuariosController : ControllerBase
{
    private readonly AppDbContext _context;

    public UsuariosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UsuarioResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var usuarios = await _context.Usuarios
            .AsNoTracking()
            .Include(u => u.UsuariosRoles)
                .ThenInclude(ur => ur.Rol)
            .ToListAsync(cancellationToken);

        return Ok(usuarios.Select(ToDto));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<UsuarioResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .AsNoTracking()
            .Include(u => u.UsuariosRoles)
                .ThenInclude(ur => ur.Rol)
            .FirstOrDefaultAsync(u => u.UsuarioId == id, cancellationToken);

        if (usuario is null)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        return Ok(ToDto(usuario));
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioResponseDto>> Create(
        [FromBody] CrearUsuarioDto input,
        CancellationToken cancellationToken)
    {
        // Mismo formato de email que usa el login.
        var email = input.Email.Trim().ToLowerInvariant();

        if (await _context.Usuarios.AnyAsync(u => u.Email.ToLower() == email, cancellationToken))
            return Conflict(new { mensaje = $"Ya existe un usuario con el email '{email}'." });

        var ahora = DateTime.UtcNow;
        var usuario = new Usuario
        {
            Email = email,
            PasswordHash = PedidosPasswordHasher.HashPassword(input.Password),
            Nombres = input.Nombres.Trim(),
            Apellidos = input.Apellidos.Trim(),
            Telefono = input.Telefono,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };

        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = usuario.UsuarioId }, ToDto(usuario));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] ActualizarUsuarioDto input,
        CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.UsuarioId == id, cancellationToken);

        if (usuario is null)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        usuario.Nombres = input.Nombres.Trim();
        usuario.Apellidos = input.Apellidos.Trim();
        usuario.Telefono = input.Telefono;
        usuario.ActualizadoEn = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:long}/estado")]
    public async Task<IActionResult> CambiarEstado(
        long id,
        [FromBody] CambiarEstadoUsuarioDto input,
        CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.UsuarioId == id, cancellationToken);

        if (usuario is null)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        usuario.Estado = input.Estado;
        usuario.ActualizadoEn = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.UsuarioId == id, cancellationToken);

        if (usuario is null)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        _context.Usuarios.Remove(usuario);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpGet("{id:long}/roles")]
    public async Task<ActionResult<IEnumerable<Rol>>> GetRoles(long id, CancellationToken cancellationToken)
    {
        var usuarioExiste = await _context.Usuarios
            .AnyAsync(u => u.UsuarioId == id, cancellationToken);

        if (!usuarioExiste)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        var roles = await _context.UsuariosRoles
            .AsNoTracking()
            .Where(ur => ur.UsuarioId == id)
            .Select(ur => ur.Rol)
            .ToListAsync(cancellationToken);

        return Ok(roles);
    }

    [HttpPost("{id:long}/roles/{rolId:int}")]
    public async Task<ActionResult<UsuarioRol>> AssignRol(long id, int rolId, CancellationToken cancellationToken)
    {
        var usuarioExiste = await _context.Usuarios
            .AnyAsync(u => u.UsuarioId == id, cancellationToken);

        if (!usuarioExiste)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        var rolExiste = await _context.Roles
            .AnyAsync(r => r.RolId == rolId, cancellationToken);

        if (!rolExiste)
            return NotFound(new { mensaje = $"Rol con ID {rolId} no encontrado." });

        var yaAsignado = await _context.UsuariosRoles
            .AnyAsync(ur => ur.UsuarioId == id && ur.RolId == rolId, cancellationToken);

        if (yaAsignado)
            return Conflict(new { mensaje = $"El rol {rolId} ya está asignado al usuario {id}." });

        var usuarioRol = new UsuarioRol
        {
            UsuarioId = id,
            RolId = rolId,
            AsignadoEn = DateTime.UtcNow
        };

        _context.UsuariosRoles.Add(usuarioRol);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetRoles), new { id }, usuarioRol);
    }

    [HttpDelete("{id:long}/roles/{rolId:int}")]
    public async Task<IActionResult> RemoveRol(long id, int rolId, CancellationToken cancellationToken)
    {
        var usuarioRol = await _context.UsuariosRoles
            .FirstOrDefaultAsync(ur => ur.UsuarioId == id && ur.RolId == rolId, cancellationToken);

        if (usuarioRol is null)
            return NotFound(new { mensaje = $"La relación entre el usuario {id} y el rol {rolId} no existe." });

        _context.UsuariosRoles.Remove(usuarioRol);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private static UsuarioResponseDto ToDto(Usuario u) => new()
    {
        UsuarioId = u.UsuarioId,
        Email = u.Email,
        Nombres = u.Nombres,
        Apellidos = u.Apellidos,
        Telefono = u.Telefono,
        Estado = u.Estado,
        EmailVerificado = u.EmailVerificado,
        UltimoAcceso = u.UltimoAcceso,
        CreadoEn = u.CreadoEn,
        ActualizadoEn = u.ActualizadoEn,
        Roles = u.UsuariosRoles.Select(ur => new UsuarioRolResponseDto
        {
            UsuarioId = ur.UsuarioId,
            RolId = ur.RolId,
            NombreRol = ur.Rol.Nombre,
            Ambito = ur.Rol.Ambito,
            AsignadoEn = ur.AsignadoEn
        }).ToList()
    };
}