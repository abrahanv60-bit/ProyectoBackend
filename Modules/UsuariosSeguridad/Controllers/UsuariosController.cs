using Backend.Data;
using Backend.Modules.UsuariosSeguridad.DTOs.Usuarios;
using Backend.Modules.UsuariosSeguridad.DTOs.UsuariosRoles;
using Backend.Modules.UsuariosSeguridad.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.UsuariosSeguridad.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize]
public class UsuariosController : ControllerBase
{
    private readonly AppDbContext _context;

    public UsuariosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [AppAuthorize(SoloAdminPlataforma = true)]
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
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma && currentUser.UsuarioId != id)
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar el perfil de otro usuario.");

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
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<UsuarioResponseDto>> Create(
        [FromBody] CrearUsuarioDto input,
        CancellationToken cancellationToken)
    {
        var email = input.Email.Trim().ToLowerInvariant();

        if (await _context.Usuarios.AnyAsync(u => u.Email.ToLower() == email, cancellationToken))
            return Conflict(new { mensaje = $"Ya existe un usuario con el email '{email}'." });

        var ahora = DateTime.UtcNow;
        var usuario = new Usuario
        {
            Email = email,
            PasswordHash = PasswordHasher.HashPassword(input.Password),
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
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma && currentUser.UsuarioId != id)
            return AuthHelper.ForbiddenResult("No tienes permiso para modificar el perfil de otro usuario.");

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
    [AppAuthorize(SoloAdminPlataforma = true)]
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
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.UsuarioId == id, cancellationToken);

        if (usuario is null)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        var tieneDependenciasRestrictivas = await _context.Pedidos.AnyAsync(p => p.UsuarioId == id, cancellationToken)
            || await _context.MovimientosInventario.AnyAsync(m => m.UsuarioId == id, cancellationToken);

        if (tieneDependenciasRestrictivas)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el usuario {id} porque tiene pedidos o movimientos de inventario asociados. Considere cambiar su estado a INACTIVO o SUSPENDIDO."
            });
        }

        _context.Usuarios.Remove(usuario);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el usuario {id} porque está referenciado por otros registros."
            });
        }

        return NoContent();
    }

    [HttpGet("{id:long}/roles")]
    public async Task<ActionResult<IEnumerable<UsuarioRolResponseDto>>> GetRoles(long id, CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma && currentUser.UsuarioId != id)
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los roles de otro usuario.");

        var usuarioExiste = await _context.Usuarios
            .AnyAsync(u => u.UsuarioId == id, cancellationToken);

        if (!usuarioExiste)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        var roles = await _context.UsuariosRoles
            .AsNoTracking()
            .Where(ur => ur.UsuarioId == id)
            .Select(ur => new UsuarioRolResponseDto
            {
                UsuarioId = ur.UsuarioId,
                RolId = ur.RolId,
                NombreRol = ur.Rol.Nombre,
                Ambito = ur.Rol.Ambito,
                AsignadoEn = ur.AsignadoEn
            })
            .ToListAsync(cancellationToken);

        return Ok(roles);
    }

    [HttpPost("{id:long}/roles")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public Task<ActionResult<UsuarioRolResponseDto>> AssignRolBody(
        long id,
        [FromBody] AsignarRolUsuarioDto input,
        CancellationToken cancellationToken)
    {
        return AssignRol(id, input.RolId, cancellationToken);
    }

    [HttpPost("{id:long}/roles/{rolId:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<UsuarioRolResponseDto>> AssignRol(long id, int rolId, CancellationToken cancellationToken)
    {
        var usuarioExiste = await _context.Usuarios
            .AnyAsync(u => u.UsuarioId == id, cancellationToken);

        if (!usuarioExiste)
            return NotFound(new { mensaje = $"Usuario con ID {id} no encontrado." });

        var rol = await _context.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RolId == rolId, cancellationToken);

        if (rol is null)
            return NotFound(new { mensaje = $"Rol con ID {rolId} no encontrado." });

        if (!string.Equals(rol.Ambito, "PLATAFORMA", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                mensaje = "En usuarios_roles solo se pueden asignar roles de ámbito 'PLATAFORMA'. Para roles de ámbito 'EMPRESA', vincule al usuario en la empresa correspondiente."
            });
        }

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

        var response = new UsuarioRolResponseDto
        {
            UsuarioId = usuarioRol.UsuarioId,
            RolId = usuarioRol.RolId,
            NombreRol = rol.Nombre,
            Ambito = rol.Ambito,
            AsignadoEn = usuarioRol.AsignadoEn
        };

        return CreatedAtAction(nameof(GetRoles), new { id }, response);
    }

    [HttpDelete("{id:long}/roles/{rolId:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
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
