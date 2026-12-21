using System.Text.Json;
using Backend.Data;
using Backend.Modules.UsuariosSeguridad.DTOs.Auditorias;
using Backend.Modules.UsuariosSeguridad.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.UsuariosSeguridad.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize(SoloAdminPlataforma = true)]
public class AuditoriasController : ControllerBase
{
    private readonly AppDbContext _context;

    public AuditoriasController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AuditoriaResponseDto>>> GetAll(
        [FromQuery] AuditoriaFiltroDto filtro,
        [FromQuery] string? tabla,
        CancellationToken cancellationToken)
    {
        var query = _context.Auditorias.AsNoTracking();

        var tablaFiltro = !string.IsNullOrWhiteSpace(filtro.TablaAfectada)
            ? filtro.TablaAfectada.Trim()
            : tabla?.Trim();

        if (!string.IsNullOrWhiteSpace(tablaFiltro))
            query = query.Where(a => a.TablaAfectada == tablaFiltro);

        if (filtro.UsuarioId.HasValue)
            query = query.Where(a => a.UsuarioId == filtro.UsuarioId.Value);

        if (!string.IsNullOrWhiteSpace(filtro.Accion))
            query = query.Where(a => a.Accion == filtro.Accion.Trim());

        if (filtro.FechaDesde.HasValue)
        {
            var desdeUtc = DateTime.SpecifyKind(filtro.FechaDesde.Value, DateTimeKind.Utc);
            query = query.Where(a => a.FechaEvento >= desdeUtc);
        }

        if (filtro.FechaHasta.HasValue)
        {
            var hastaUtc = DateTime.SpecifyKind(filtro.FechaHasta.Value, DateTimeKind.Utc);
            query = query.Where(a => a.FechaEvento <= hastaUtc);
        }

        var pagina = Math.Max(1, filtro.Pagina);
        var tamanoPagina = Math.Clamp(filtro.TamanoPagina, 1, 200);

        var total = await query.CountAsync(cancellationToken);
        Response.Headers["X-Total-Count"] = total.ToString();

        var auditorias = await query
            .OrderByDescending(a => a.FechaEvento)
            .ThenByDescending(a => a.AuditoriaId)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        return Ok(auditorias.Select(ToDto));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<AuditoriaResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var auditoria = await _context.Auditorias
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AuditoriaId == id, cancellationToken);

        if (auditoria is null)
            return NotFound(new { mensaje = $"Registro de auditoría con ID {id} no encontrado." });

        return Ok(ToDto(auditoria));
    }

    [HttpPost]
    public async Task<ActionResult<AuditoriaResponseDto>> Create(
        [FromBody] CrearAuditoriaDto input,
        CancellationToken cancellationToken)
    {
        if (input.UsuarioId.HasValue)
        {
            var usuarioExiste = await _context.Usuarios
                .AnyAsync(u => u.UsuarioId == input.UsuarioId.Value, cancellationToken);

            if (!usuarioExiste)
                return NotFound(new { mensaje = $"Usuario con ID {input.UsuarioId.Value} no encontrado." });
        }

        var datosAnteriores = string.IsNullOrWhiteSpace(input.DatosAnteriores)
            ? null
            : input.DatosAnteriores.Trim();

        if (datosAnteriores is not null)
        {
            try
            {
                using var _ = JsonDocument.Parse(datosAnteriores);
            }
            catch (JsonException)
            {
                return BadRequest(new { mensaje = "El campo DatosAnteriores debe contener un JSON válido." });
            }
        }

        var datosNuevos = string.IsNullOrWhiteSpace(input.DatosNuevos)
            ? null
            : input.DatosNuevos.Trim();

        if (datosNuevos is not null)
        {
            try
            {
                using var _ = JsonDocument.Parse(datosNuevos);
            }
            catch (JsonException)
            {
                return BadRequest(new { mensaje = "El campo DatosNuevos debe contener un JSON válido." });
            }
        }

        var ipOrigen = string.IsNullOrWhiteSpace(input.IpOrigen)
            ? HttpContext.Connection.RemoteIpAddress?.ToString()
            : input.IpOrigen.Trim();

        var headerUserAgent = Request.Headers.UserAgent.ToString();
        var userAgent = !string.IsNullOrWhiteSpace(input.UserAgent)
            ? input.UserAgent.Trim()
            : (string.IsNullOrWhiteSpace(headerUserAgent) ? null : headerUserAgent);

        if (userAgent is not null && userAgent.Length > 255)
            userAgent = userAgent[..255];

        var auditoria = new Auditoria
        {
            UsuarioId = input.UsuarioId,
            TablaAfectada = input.TablaAfectada.Trim(),
            RegistroId = input.RegistroId.Trim(),
            Accion = input.Accion.Trim().ToUpperInvariant(),
            DatosAnteriores = datosAnteriores,
            DatosNuevos = datosNuevos,
            IpOrigen = ipOrigen,
            UserAgent = userAgent,
            FechaEvento = DateTime.UtcNow
        };

        _context.Auditorias.Add(auditoria);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = auditoria.AuditoriaId }, ToDto(auditoria));
    }

    private static AuditoriaResponseDto ToDto(Auditoria a) => new()
    {
        AuditoriaId = a.AuditoriaId,
        UsuarioId = a.UsuarioId,
        TablaAfectada = a.TablaAfectada,
        RegistroId = a.RegistroId,
        Accion = a.Accion,
        DatosAnteriores = a.DatosAnteriores,
        DatosNuevos = a.DatosNuevos,
        IpOrigen = a.IpOrigen,
        UserAgent = a.UserAgent,
        FechaEvento = a.FechaEvento
    };
}
