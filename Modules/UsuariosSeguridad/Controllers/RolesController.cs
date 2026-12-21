using Backend.Data;
using Backend.Modules.UsuariosSeguridad.DTOs.Permisos;
using Backend.Modules.UsuariosSeguridad.DTOs.Roles;
using Backend.Modules.UsuariosSeguridad.DTOs.RolesPermisos;
using Backend.Modules.UsuariosSeguridad.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.UsuariosSeguridad.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize]
public class RolesController : ControllerBase
{
    private static readonly HashSet<string> AmbitosPermitidos = ["PLATAFORMA", "EMPRESA"];
    private readonly AppDbContext _context;

    public RolesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<RolResponseDto>>> GetAll(
        [FromQuery] string? ambito,
        CancellationToken cancellationToken)
    {
        var query = _context.Roles
            .AsNoTracking()
            .Include(r => r.RolesPermisos)
                .ThenInclude(rp => rp.Permiso)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(ambito))
        {
            var ambitoNormalizado = ambito.Trim().ToUpperInvariant();
            query = query.Where(r => r.Ambito == ambitoNormalizado);
        }

        var roles = await query
            .OrderBy(r => r.Ambito)
            .ThenBy(r => r.Nombre)
            .ToListAsync(cancellationToken);

        return Ok(roles.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RolResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var rol = await _context.Roles
            .AsNoTracking()
            .Include(r => r.RolesPermisos)
                .ThenInclude(rp => rp.Permiso)
            .FirstOrDefaultAsync(r => r.RolId == id, cancellationToken);

        if (rol is null)
            return NotFound(new { mensaje = $"Rol con ID {id} no encontrado." });

        return Ok(ToDto(rol));
    }

    [HttpPost]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<RolResponseDto>> Create(
        [FromBody] CrearRolDto input,
        CancellationToken cancellationToken)
    {
        var ambito = input.Ambito.Trim().ToUpperInvariant();
        if (!AmbitosPermitidos.Contains(ambito))
        {
            return BadRequest(new
            {
                mensaje = "Ámbito inválido. Valores permitidos: PLATAFORMA, EMPRESA."
            });
        }

        var nombre = input.Nombre.Trim();
        var nombreExiste = await _context.Roles
            .AnyAsync(r => r.Nombre == nombre, cancellationToken);

        if (nombreExiste)
            return Conflict(new { mensaje = $"Ya existe un rol con el nombre '{nombre}'." });

        var rol = new Rol
        {
            Nombre = nombre,
            Ambito = ambito,
            Descripcion = input.Descripcion.Trim()
        };

        _context.Roles.Add(rol);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = rol.RolId }, ToDto(rol));
    }

    [HttpPut("{id:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<RolResponseDto>> Update(
        int id,
        [FromBody] ActualizarRolDto input,
        CancellationToken cancellationToken)
    {
        var rol = await _context.Roles
            .Include(r => r.RolesPermisos)
                .ThenInclude(rp => rp.Permiso)
            .FirstOrDefaultAsync(r => r.RolId == id, cancellationToken);

        if (rol is null)
            return NotFound(new { mensaje = $"Rol con ID {id} no encontrado." });

        var ambito = input.Ambito.Trim().ToUpperInvariant();
        if (!AmbitosPermitidos.Contains(ambito))
        {
            return BadRequest(new
            {
                mensaje = "Ámbito inválido. Valores permitidos: PLATAFORMA, EMPRESA."
            });
        }

        var nombre = input.Nombre.Trim();
        var nombreDuplicado = await _context.Roles
            .AnyAsync(r => r.Nombre == nombre && r.RolId != id, cancellationToken);

        if (nombreDuplicado)
            return Conflict(new { mensaje = $"El nombre '{nombre}' ya está en uso por otro rol." });

        rol.Nombre = nombre;
        rol.Ambito = ambito;
        rol.Descripcion = input.Descripcion.Trim();

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(rol));
    }

    [HttpDelete("{id:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var rol = await _context.Roles
            .FirstOrDefaultAsync(r => r.RolId == id, cancellationToken);

        if (rol is null)
            return NotFound(new { mensaje = $"Rol con ID {id} no encontrado." });

        var enUso = await _context.UsuariosRoles.AnyAsync(ur => ur.RolId == id, cancellationToken)
            || await _context.EmpresasUsuarios.AnyAsync(eu => eu.RolId == id, cancellationToken);

        if (enUso)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el rol {id} porque está asignado a uno o más usuarios o empresas."
            });
        }

        _context.Roles.Remove(rol);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el rol {id} por restricción de llave foránea."
            });
        }

        return NoContent();
    }

    [HttpGet("{id:int}/permisos")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<IEnumerable<PermisoResponseDto>>> GetPermisos(
        int id,
        CancellationToken cancellationToken)
    {
        var rolExiste = await _context.Roles
            .AnyAsync(r => r.RolId == id, cancellationToken);

        if (!rolExiste)
            return NotFound(new { mensaje = $"Rol con ID {id} no encontrado." });

        var permisos = await _context.RolesPermisos
            .AsNoTracking()
            .Where(rp => rp.RolId == id)
            .Select(rp => rp.Permiso)
            .OrderBy(p => p.Modulo)
            .ThenBy(p => p.Codigo)
            .ToListAsync(cancellationToken);

        return Ok(permisos.Select(PermisosController.ToDto));
    }

    [HttpPost("{id:int}/permisos")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<RolResponseDto>> AssignPermisosLote(
        int id,
        [FromBody] AsignarPermisosRolDto input,
        CancellationToken cancellationToken)
    {
        var rolExiste = await _context.Roles
            .AnyAsync(r => r.RolId == id, cancellationToken);

        if (!rolExiste)
            return NotFound(new { mensaje = $"Rol con ID {id} no encontrado." });

        var idsSolicitados = input.PermisoIds.Distinct().ToList();
        var idsExistentes = await _context.Permisos
            .AsNoTracking()
            .Where(p => idsSolicitados.Contains(p.PermisoId))
            .Select(p => p.PermisoId)
            .ToListAsync(cancellationToken);

        var faltantes = idsSolicitados.Except(idsExistentes).ToList();
        if (faltantes.Count > 0)
        {
            return NotFound(new
            {
                mensaje = $"Los siguientes permisos no existen: {string.Join(", ", faltantes)}."
            });
        }

        var yaAsignados = await _context.RolesPermisos
            .AsNoTracking()
            .Where(rp => rp.RolId == id && idsSolicitados.Contains(rp.PermisoId))
            .Select(rp => rp.PermisoId)
            .ToListAsync(cancellationToken);

        var nuevos = idsSolicitados
            .Except(yaAsignados)
            .Select(permisoId => new RolPermiso
            {
                RolId = id,
                PermisoId = permisoId
            })
            .ToList();

        if (nuevos.Count > 0)
        {
            _context.RolesPermisos.AddRange(nuevos);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var rolActualizado = await _context.Roles
            .AsNoTracking()
            .Include(r => r.RolesPermisos)
                .ThenInclude(rp => rp.Permiso)
            .FirstAsync(r => r.RolId == id, cancellationToken);

        return Ok(ToDto(rolActualizado));
    }

    [HttpPost("{id:int}/permisos/{permisoId:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<PermisoResponseDto>> AssignPermiso(
        int id,
        int permisoId,
        CancellationToken cancellationToken)
    {
        var rolExiste = await _context.Roles
            .AnyAsync(r => r.RolId == id, cancellationToken);

        if (!rolExiste)
            return NotFound(new { mensaje = $"Rol con ID {id} no encontrado." });

        var permiso = await _context.Permisos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PermisoId == permisoId, cancellationToken);

        if (permiso is null)
            return NotFound(new { mensaje = $"Permiso con ID {permisoId} no encontrado." });

        var yaAsignado = await _context.RolesPermisos
            .AnyAsync(rp => rp.RolId == id && rp.PermisoId == permisoId, cancellationToken);

        if (yaAsignado)
            return Conflict(new { mensaje = $"El permiso {permisoId} ya está asignado al rol {id}." });

        var rolPermiso = new RolPermiso
        {
            RolId = id,
            PermisoId = permisoId
        };

        _context.RolesPermisos.Add(rolPermiso);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetPermisos), new { id }, PermisosController.ToDto(permiso));
    }

    [HttpDelete("{id:int}/permisos/{permisoId:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<IActionResult> RemovePermiso(int id, int permisoId, CancellationToken cancellationToken)
    {
        var rolPermiso = await _context.RolesPermisos
            .FirstOrDefaultAsync(rp => rp.RolId == id && rp.PermisoId == permisoId, cancellationToken);

        if (rolPermiso is null)
            return NotFound(new { mensaje = $"La relación entre el rol {id} y el permiso {permisoId} no existe." });

        _context.RolesPermisos.Remove(rolPermiso);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private static RolResponseDto ToDto(Rol r) => new()
    {
        RolId = r.RolId,
        Nombre = r.Nombre,
        Ambito = r.Ambito,
        Descripcion = r.Descripcion,
        Permisos = r.RolesPermisos
            .Select(rp => PermisosController.ToDto(rp.Permiso))
            .OrderBy(p => p.Modulo)
            .ThenBy(p => p.Codigo)
            .ToList()
    };
}
