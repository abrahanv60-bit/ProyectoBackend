using Backend.Data;
using Backend.Modules.EmpresasTiendas.DTOs.Almacenes;
using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.EmpresasTiendas.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:long}/almacenes")]
[AppAuthorize]
public class AlmacenesController : ControllerBase
{
    private readonly AppDbContext _context;

    public AlmacenesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AlmacenResponseDto>>> GetAll(
        long empresaId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los almacenes de esta empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        var almacenes = await _context.Almacenes
            .AsNoTracking()
            .Where(a => a.EmpresaId == empresaId)
            .Select(a => ToDto(a))
            .ToListAsync(cancellationToken);

        return Ok(almacenes);
    }

    [HttpGet("{almacenId:long}")]
    public async Task<ActionResult<AlmacenResponseDto>> GetById(
        long empresaId,
        long almacenId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los almacenes de esta empresa.");

        var almacen = await _context.Almacenes
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.AlmacenId == almacenId && a.EmpresaId == empresaId, cancellationToken);

        if (almacen is null) return NotFound();

        return Ok(ToDto(almacen));
    }

    [HttpPost]
    public async Task<ActionResult<AlmacenResponseDto>> Create(
        long empresaId,
        AlmacenCreateDto dto,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para crear almacenes en esta empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        if (!await _context.Direcciones.AnyAsync(d => d.DireccionId == dto.DireccionId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la dirección {dto.DireccionId}." });

        if (dto.SucursalId is not null)
        {
            var sucursalValida = await _context.Sucursales
                .AnyAsync(s => s.SucursalId == dto.SucursalId && s.EmpresaId == empresaId, cancellationToken);

            if (!sucursalValida)
                return BadRequest(new { mensaje = "La sucursal indicada no pertenece a esta empresa." });
        }

        var codigoRepetido = await _context.Almacenes
            .AnyAsync(a => a.EmpresaId == empresaId && a.CodigoAlmacen == dto.CodigoAlmacen, cancellationToken);

        if (codigoRepetido)
            return Conflict(new { mensaje = $"Ya existe un almacén con el código '{dto.CodigoAlmacen}' en esta empresa." });

        var almacen = new Almacen
        {
            EmpresaId = empresaId,
            SucursalId = dto.SucursalId,
            DireccionId = dto.DireccionId,
            Nombre = dto.Nombre,
            CodigoAlmacen = dto.CodigoAlmacen
        };

        _context.Almacenes.Add(almacen);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { empresaId, almacenId = almacen.AlmacenId }, ToDto(almacen));
    }

    [HttpPut("{almacenId:long}")]
    public async Task<IActionResult> Update(
        long empresaId,
        long almacenId,
        AlmacenUpdateDto dto,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para modificar los almacenes de esta empresa.");

        var almacen = await _context.Almacenes
            .FirstOrDefaultAsync(a => a.AlmacenId == almacenId && a.EmpresaId == empresaId, cancellationToken);

        if (almacen is null) return NotFound();

        almacen.Nombre = dto.Nombre;
        almacen.Activo = dto.Activo;

        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static AlmacenResponseDto ToDto(Almacen a) => new()
    {
        AlmacenId = a.AlmacenId,
        EmpresaId = a.EmpresaId,
        SucursalId = a.SucursalId,
        DireccionId = a.DireccionId,
        Nombre = a.Nombre,
        CodigoAlmacen = a.CodigoAlmacen,
        Activo = a.Activo
    };
}
