using Backend.Data;
using Backend.Modules.PagosEnvios.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PagosEnvios.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
public class AuditoriaController : ControllerBase
{
    private readonly AppDbContext _context;

    public AuditoriaController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/v1/Auditoria
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AuditoriaResponseDto>>> GetAll()
    {
        var auditorias = await _context.Auditorias
            .AsNoTracking()
            .OrderByDescending(a => a.FechaEvento)
            .Select(a => new AuditoriaResponseDto(
                a.AuditoriaId,
                a.UsuarioId,
                a.TablaAfectada,
                a.RegistroId,
                a.Accion,
                a.DatosAnteriores,
                a.DatosNuevos,
                a.IpOrigen,
                a.UserAgent,
                a.FechaEvento
            ))
            .ToListAsync();

        return Ok(auditorias);
    }

    // GET: api/v1/Auditoria/5
    [HttpGet("{id:long}")]
    public async Task<ActionResult<AuditoriaResponseDto>> GetById(long id)
    {
        var auditoria = await _context.Auditorias
            .AsNoTracking()
            .Where(a => a.AuditoriaId == id)
            .Select(a => new AuditoriaResponseDto(
                a.AuditoriaId,
                a.UsuarioId,
                a.TablaAfectada,
                a.RegistroId,
                a.Accion,
                a.DatosAnteriores,
                a.DatosNuevos,
                a.IpOrigen,
                a.UserAgent,
                a.FechaEvento
            ))
            .FirstOrDefaultAsync();

        if (auditoria == null)
            return NotFound();

        return Ok(auditoria);
    }

    // GET: api/v1/Auditoria/usuario/5
    [HttpGet("usuario/{usuarioId:long}")]
    public async Task<ActionResult<IEnumerable<AuditoriaResponseDto>>> GetByUsuario(long usuarioId)
    {
        var auditorias = await _context.Auditorias
            .AsNoTracking()
            .Where(a => a.UsuarioId == usuarioId)
            .OrderByDescending(a => a.FechaEvento)
            .Select(a => new AuditoriaResponseDto(
                a.AuditoriaId,
                a.UsuarioId,
                a.TablaAfectada,
                a.RegistroId,
                a.Accion,
                a.DatosAnteriores,
                a.DatosNuevos,
                a.IpOrigen,
                a.UserAgent,
                a.FechaEvento
            ))
            .ToListAsync();

        return Ok(auditorias);
    }

    // GET: api/v1/Auditoria/tabla/Pagos
    [HttpGet("tabla/{tabla}")]
    public async Task<ActionResult<IEnumerable<AuditoriaResponseDto>>> GetByTabla(string tabla)
    {
        var auditorias = await _context.Auditorias
            .AsNoTracking()
            .Where(a => a.TablaAfectada == tabla)
            .OrderByDescending(a => a.FechaEvento)
            .Select(a => new AuditoriaResponseDto(
                a.AuditoriaId,
                a.UsuarioId,
                a.TablaAfectada,
                a.RegistroId,
                a.Accion,
                a.DatosAnteriores,
                a.DatosNuevos,
                a.IpOrigen,
                a.UserAgent,
                a.FechaEvento
            ))
            .ToListAsync();

        return Ok(auditorias);
    }
}