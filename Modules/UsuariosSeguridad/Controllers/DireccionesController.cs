using Backend.Data;
using Backend.Modules.UsuariosSeguridad.DTOs.Direcciones;
using Backend.Modules.UsuariosSeguridad.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.UsuariosSeguridad.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize]
public class DireccionesController : ControllerBase
{
    private readonly AppDbContext _context;

    public DireccionesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DireccionResponseDto>>> GetAll(
        [FromQuery] long? usuarioId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var query = _context.Direcciones.AsNoTracking();

        if (!currentUser.EsAdminPlataforma)
        {
            if (usuarioId.HasValue && usuarioId.Value != currentUser.UsuarioId)
                return AuthHelper.ForbiddenResult("No tienes permiso para consultar las direcciones de otro usuario.");

            query = query.Where(d => d.UsuarioId == currentUser.UsuarioId);
        }
        else if (usuarioId.HasValue)
        {
            query = query.Where(d => d.UsuarioId == usuarioId.Value);
        }

        var direcciones = await query
            .OrderByDescending(d => d.EsPrincipal)
            .ThenByDescending(d => d.DireccionId)
            .ToListAsync(cancellationToken);

        return Ok(direcciones.Select(ToDto));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<DireccionResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var direccion = await _context.Direcciones
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DireccionId == id, cancellationToken);

        if (direccion is null)
            return NotFound(new { mensaje = $"Dirección con ID {id} no encontrada." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!await TieneAccesoDireccionAsync(direccion, currentUser, cancellationToken))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar esta dirección.");

        return Ok(ToDto(direccion));
    }

    [HttpPost]
    public async Task<ActionResult<DireccionResponseDto>> Create(
        [FromBody] CrearDireccionDto input,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;

        var usuarioIdObjetivo = input.UsuarioId;
        if (!currentUser.EsAdminPlataforma)
        {
            if (usuarioIdObjetivo.HasValue && usuarioIdObjetivo.Value != currentUser.UsuarioId)
                return AuthHelper.ForbiddenResult("No puedes registrar direcciones a nombre de otro usuario.");

            usuarioIdObjetivo ??= currentUser.UsuarioId;
        }

        if (usuarioIdObjetivo.HasValue)
        {
            var usuarioExiste = await _context.Usuarios
                .AnyAsync(u => u.UsuarioId == usuarioIdObjetivo.Value, cancellationToken);

            if (!usuarioExiste)
                return NotFound(new { mensaje = $"Usuario con ID {usuarioIdObjetivo.Value} no encontrado." });
        }

        if (input.EsPrincipal && usuarioIdObjetivo.HasValue)
        {
            await DesmarcarDireccionesPrincipalesAsync(usuarioIdObjetivo.Value, null, cancellationToken);
        }

        var direccion = new Direccion
        {
            UsuarioId = usuarioIdObjetivo,
            Alias = Normalizar(input.Alias),
            PaisIso = input.PaisIso.Trim().ToUpperInvariant(),
            DepartamentoEstado = input.DepartamentoEstado.Trim(),
            Ciudad = input.Ciudad.Trim(),
            CodigoPostal = input.CodigoPostal.Trim(),
            LineaDireccion1 = input.LineaDireccion1.Trim(),
            LineaDireccion2 = Normalizar(input.LineaDireccion2),
            Referencia = Normalizar(input.Referencia),
            Latitud = input.Latitud,
            Longitud = input.Longitud,
            EsPrincipal = input.EsPrincipal
        };

        _context.Direcciones.Add(direccion);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = direccion.DireccionId }, ToDto(direccion));
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<DireccionResponseDto>> Update(
        long id,
        [FromBody] ActualizarDireccionDto input,
        CancellationToken cancellationToken)
    {
        var direccion = await _context.Direcciones
            .FirstOrDefaultAsync(d => d.DireccionId == id, cancellationToken);

        if (direccion is null)
            return NotFound(new { mensaje = $"Dirección con ID {id} no encontrada." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!await TieneAccesoDireccionAsync(direccion, currentUser, cancellationToken))
            return AuthHelper.ForbiddenResult("No tienes permiso para modificar esta dirección.");

        var usuarioIdObjetivo = currentUser.EsAdminPlataforma
            ? (input.UsuarioId ?? direccion.UsuarioId)
            : direccion.UsuarioId;

        if (usuarioIdObjetivo.HasValue)
        {
            var usuarioExiste = await _context.Usuarios
                .AnyAsync(u => u.UsuarioId == usuarioIdObjetivo.Value, cancellationToken);

            if (!usuarioExiste)
                return NotFound(new { mensaje = $"Usuario con ID {usuarioIdObjetivo.Value} no encontrado." });
        }

        if (input.EsPrincipal && usuarioIdObjetivo.HasValue)
        {
            await DesmarcarDireccionesPrincipalesAsync(usuarioIdObjetivo.Value, id, cancellationToken);
        }

        direccion.UsuarioId = usuarioIdObjetivo;
        direccion.Alias = Normalizar(input.Alias);
        direccion.PaisIso = input.PaisIso.Trim().ToUpperInvariant();
        direccion.DepartamentoEstado = input.DepartamentoEstado.Trim();
        direccion.Ciudad = input.Ciudad.Trim();
        direccion.CodigoPostal = input.CodigoPostal.Trim();
        direccion.LineaDireccion1 = input.LineaDireccion1.Trim();
        direccion.LineaDireccion2 = Normalizar(input.LineaDireccion2);
        direccion.Referencia = Normalizar(input.Referencia);
        direccion.Latitud = input.Latitud;
        direccion.Longitud = input.Longitud;
        direccion.EsPrincipal = input.EsPrincipal;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(direccion));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var direccion = await _context.Direcciones
            .FirstOrDefaultAsync(d => d.DireccionId == id, cancellationToken);

        if (direccion is null)
            return NotFound(new { mensaje = $"Dirección con ID {id} no encontrada." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!await TieneAccesoDireccionAsync(direccion, currentUser, cancellationToken))
            return AuthHelper.ForbiddenResult("No tienes permiso para eliminar esta dirección.");

        var enUso = await _context.Sucursales.AnyAsync(s => s.DireccionId == id, cancellationToken)
            || await _context.Almacenes.AnyAsync(a => a.DireccionId == id, cancellationToken);

        if (enUso)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar la dirección {id} porque está asignada a una o más sucursales o almacenes."
            });
        }

        _context.Direcciones.Remove(direccion);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar la dirección {id} por restricción de llave foránea."
            });
        }

        return NoContent();
    }

    private async Task DesmarcarDireccionesPrincipalesAsync(
        long usuarioId,
        long? exceptoDireccionId,
        CancellationToken cancellationToken)
    {
        var principales = await _context.Direcciones
            .Where(d => d.UsuarioId == usuarioId
                && d.EsPrincipal
                && (!exceptoDireccionId.HasValue || d.DireccionId != exceptoDireccionId.Value))
            .ToListAsync(cancellationToken);

        foreach (var dir in principales)
            dir.EsPrincipal = false;
    }

    private async Task<bool> TieneAccesoDireccionAsync(
        Direccion direccion,
        AuthUser currentUser,
        CancellationToken cancellationToken)
    {
        if (currentUser.EsAdminPlataforma)
            return true;

        if (direccion.UsuarioId.HasValue)
            return direccion.UsuarioId.Value == currentUser.UsuarioId;

        if (currentUser.EmpresasIds.Count == 0)
            return false;

        var usadaEnEmpresa = await _context.Sucursales
                .AnyAsync(s => s.DireccionId == direccion.DireccionId && currentUser.EmpresasIds.Contains(s.EmpresaId), cancellationToken)
            || await _context.Almacenes
                .AnyAsync(a => a.DireccionId == direccion.DireccionId && currentUser.EmpresasIds.Contains(a.EmpresaId), cancellationToken);

        return usadaEnEmpresa;
    }

    private static DireccionResponseDto ToDto(Direccion d) => new()
    {
        DireccionId = d.DireccionId,
        UsuarioId = d.UsuarioId,
        Alias = d.Alias,
        PaisIso = d.PaisIso,
        DepartamentoEstado = d.DepartamentoEstado,
        Ciudad = d.Ciudad,
        CodigoPostal = d.CodigoPostal,
        LineaDireccion1 = d.LineaDireccion1,
        LineaDireccion2 = d.LineaDireccion2,
        Referencia = d.Referencia,
        Latitud = d.Latitud,
        Longitud = d.Longitud,
        EsPrincipal = d.EsPrincipal
    };

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
