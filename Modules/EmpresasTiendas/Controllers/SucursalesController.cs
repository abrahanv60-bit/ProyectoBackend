using Backend.Data;
using Backend.Modules.EmpresasTiendas.DTOs.Sucursales;
using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.EmpresasTiendas.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:long}/sucursales")]
[AppAuthorize]
public class SucursalesController : ControllerBase
{
    private readonly AppDbContext _context;

    public SucursalesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SucursalResponseDto>>> GetAll(
        long empresaId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar las sucursales de esta empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        var sucursales = await _context.Sucursales
            .AsNoTracking()
            .Where(s => s.EmpresaId == empresaId)
            .Select(s => ToDto(s))
            .ToListAsync(cancellationToken);

        return Ok(sucursales);
    }

    [HttpGet("{sucursalId:long}")]
    public async Task<ActionResult<SucursalResponseDto>> GetById(
        long empresaId,
        long sucursalId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar las sucursales de esta empresa.");

        var sucursal = await _context.Sucursales
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SucursalId == sucursalId && s.EmpresaId == empresaId, cancellationToken);

        if (sucursal is null) return NotFound();

        return Ok(ToDto(sucursal));
    }

    [HttpPost]
    public async Task<ActionResult<SucursalResponseDto>> Create(
        long empresaId,
        SucursalCreateDto dto,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para crear sucursales en esta empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        if (!await _context.Direcciones.AnyAsync(d => d.DireccionId == dto.DireccionId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la dirección {dto.DireccionId}." });

        var codigoRepetido = await _context.Sucursales
            .AnyAsync(s => s.EmpresaId == empresaId && s.CodigoSucursal == dto.CodigoSucursal, cancellationToken);

        if (codigoRepetido)
            return Conflict(new { mensaje = $"Ya existe una sucursal con el código '{dto.CodigoSucursal}' en esta empresa." });

        var sucursal = new Sucursal
        {
            EmpresaId = empresaId,
            DireccionId = dto.DireccionId,
            Nombre = dto.Nombre,
            CodigoSucursal = dto.CodigoSucursal,
            Telefono = dto.Telefono
        };

        _context.Sucursales.Add(sucursal);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { empresaId, sucursalId = sucursal.SucursalId }, ToDto(sucursal));
    }

    [HttpPut("{sucursalId:long}")]
    public async Task<IActionResult> Update(
        long empresaId,
        long sucursalId,
        SucursalUpdateDto dto,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para modificar las sucursales de esta empresa.");

        var sucursal = await _context.Sucursales
            .FirstOrDefaultAsync(s => s.SucursalId == sucursalId && s.EmpresaId == empresaId, cancellationToken);

        if (sucursal is null) return NotFound();

        sucursal.Nombre = dto.Nombre;
        sucursal.Telefono = dto.Telefono;
        sucursal.Activa = dto.Activa;

        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static SucursalResponseDto ToDto(Sucursal s) => new()
    {
        SucursalId = s.SucursalId,
        EmpresaId = s.EmpresaId,
        DireccionId = s.DireccionId,
        Nombre = s.Nombre,
        CodigoSucursal = s.CodigoSucursal,
        Telefono = s.Telefono,
        Activa = s.Activa
    };
}
