using Backend.Data;
using Backend.Modules.UsuariosSeguridad.DTOs.Permisos;
using Backend.Modules.UsuariosSeguridad.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.UsuariosSeguridad.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize(SoloAdminPlataforma = true)]
public class PermisosController : ControllerBase
{
    private readonly AppDbContext _context;

    public PermisosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PermisoResponseDto>>> GetAll(
        [FromQuery] string? modulo,
        CancellationToken cancellationToken)
    {
        var query = _context.Permisos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(modulo))
            query = query.Where(p => p.Modulo == modulo.Trim());

        var permisos = await query
            .OrderBy(p => p.Modulo)
            .ThenBy(p => p.Codigo)
            .ToListAsync(cancellationToken);

        return Ok(permisos.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PermisoResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var permiso = await _context.Permisos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PermisoId == id, cancellationToken);

        if (permiso is null)
            return NotFound(new { mensaje = $"Permiso con ID {id} no encontrado." });

        return Ok(ToDto(permiso));
    }

    [HttpPost]
    public async Task<ActionResult<PermisoResponseDto>> Create(
        [FromBody] CrearPermisoDto input,
        CancellationToken cancellationToken)
    {
        var codigo = input.Codigo.Trim();
        var codigoExiste = await _context.Permisos
            .AnyAsync(p => p.Codigo == codigo, cancellationToken);

        if (codigoExiste)
            return Conflict(new { mensaje = $"Ya existe un permiso con el código '{codigo}'." });

        var permiso = new Permiso
        {
            Codigo = codigo,
            Modulo = input.Modulo.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(input.Descripcion) ? null : input.Descripcion.Trim()
        };

        _context.Permisos.Add(permiso);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = permiso.PermisoId }, ToDto(permiso));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PermisoResponseDto>> Update(
        int id,
        [FromBody] ActualizarPermisoDto input,
        CancellationToken cancellationToken)
    {
        var permiso = await _context.Permisos
            .FirstOrDefaultAsync(p => p.PermisoId == id, cancellationToken);

        if (permiso is null)
            return NotFound(new { mensaje = $"Permiso con ID {id} no encontrado." });

        var codigo = input.Codigo.Trim();
        var codigoDuplicado = await _context.Permisos
            .AnyAsync(p => p.Codigo == codigo && p.PermisoId != id, cancellationToken);

        if (codigoDuplicado)
            return Conflict(new { mensaje = $"El código '{codigo}' ya está en uso por otro permiso." });

        permiso.Codigo = codigo;
        permiso.Modulo = input.Modulo.Trim();
        permiso.Descripcion = string.IsNullOrWhiteSpace(input.Descripcion) ? null : input.Descripcion.Trim();

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(permiso));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var permiso = await _context.Permisos
            .FirstOrDefaultAsync(p => p.PermisoId == id, cancellationToken);

        if (permiso is null)
            return NotFound(new { mensaje = $"Permiso con ID {id} no encontrado." });

        _context.Permisos.Remove(permiso);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    internal static PermisoResponseDto ToDto(Permiso p) => new()
    {
        PermisoId = p.PermisoId,
        Codigo = p.Codigo,
        Modulo = p.Modulo,
        Descripcion = p.Descripcion
    };
}
