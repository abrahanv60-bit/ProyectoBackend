using Backend.Data;
using Backend.Modules.EmpresasTiendas.DTOs.Tiendas;
using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.PedidosPromociones.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.EmpresasTiendas.Controllers;

[ApiController]
[Route("api/tiendas")]
[PedidosAuthorize]
public class TiendasController : ControllerBase
{
    private readonly AppDbContext _context;

    public TiendasController(AppDbContext context) => _context = context;

    [HttpGet]
    [PedidosAllowAnonymous]
    public async Task<ActionResult<IEnumerable<TiendaResponseDto>>> GetAll(
        [FromQuery] long? empresaId,
        CancellationToken cancellationToken)
    {
        var query = _context.Tiendas.AsNoTracking().Where(t => t.Estado == "ACTIVA");
        if (empresaId.HasValue) query = query.Where(t => t.EmpresaId == empresaId.Value);

        var tiendas = await query.OrderBy(t => t.NombreTienda).ToListAsync(cancellationToken);
        return Ok(tiendas.Select(ToDto));
    }

    [HttpGet("{id:long}")]
    [PedidosAllowAnonymous]
    public async Task<ActionResult<TiendaResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var tienda = await _context.Tiendas.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TiendaId == id, cancellationToken);
        return tienda is null ? NotFound() : Ok(ToDto(tienda));
    }

    [HttpPost]
    public async Task<ActionResult<TiendaResponseDto>> Create(CrearTiendaDto dto, CancellationToken cancellationToken)
    {
        if (!PuedeGestionar(dto.EmpresaId))
            return PedidosAuthHelper.ForbiddenResult("No perteneces a esa empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == dto.EmpresaId, cancellationToken))
            return NotFound(new { mensaje = "Empresa no encontrada." });

        var error = await Validar(dto, dto.EmpresaId, null, cancellationToken);
        if (error is not null) return BadRequest(new { mensaje = error });

        var tienda = new Tienda { EmpresaId = dto.EmpresaId, CreadoEn = DateTime.UtcNow };
        Copiar(dto, tienda);
        _context.Tiendas.Add(tienda);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = tienda.TiendaId }, ToDto(tienda));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, ActualizarTiendaDto dto, CancellationToken cancellationToken)
    {
        var tienda = await _context.Tiendas.FirstOrDefaultAsync(t => t.TiendaId == id, cancellationToken);
        if (tienda is null) return NotFound();
        if (!PuedeGestionar(tienda.EmpresaId))
            return PedidosAuthHelper.ForbiddenResult("La tienda es de otra empresa.");

        var error = await Validar(dto, tienda.EmpresaId, id, cancellationToken);
        if (error is not null) return BadRequest(new { mensaje = error });

        Copiar(dto, tienda);
        tienda.Estado = dto.Estado;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // No se borra: los pedidos históricos la referencian. Se marca como cerrada.
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Cerrar(long id, CancellationToken cancellationToken)
    {
        var tienda = await _context.Tiendas.FirstOrDefaultAsync(t => t.TiendaId == id, cancellationToken);
        if (tienda is null) return NotFound();
        if (!PuedeGestionar(tienda.EmpresaId))
            return PedidosAuthHelper.ForbiddenResult("La tienda es de otra empresa.");

        tienda.Estado = "CERRADA";
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool PuedeGestionar(long empresaId)
    {
        var user = HttpContext.GetPedidosAuthUser()!;
        return user.EsAdmin || user.EmpresasIds.Contains(empresaId);
    }

    private async Task<string?> Validar(
        TiendaDatosDto dto, long empresaId, long? tiendaId, CancellationToken cancellationToken)
    {
        if (await _context.Tiendas.AnyAsync(t => t.Slug == dto.Slug && t.TiendaId != tiendaId, cancellationToken))
            return "El slug ya está en uso.";

        if (dto.SucursalPrincipalId is long sucursalId && !await _context.Sucursales.AnyAsync(
                s => s.SucursalId == sucursalId && s.EmpresaId == empresaId, cancellationToken))
            return "La sucursal principal no pertenece a la empresa.";

        return null;
    }

    private static void Copiar(TiendaDatosDto dto, Tienda tienda)
    {
        tienda.SucursalPrincipalId = dto.SucursalPrincipalId;
        tienda.NombreTienda = dto.NombreTienda.Trim();
        tienda.Slug = dto.Slug;
        tienda.Descripcion = dto.Descripcion;
        tienda.LogoUrl = dto.LogoUrl;
        tienda.BannerUrl = dto.BannerUrl;
        tienda.MonedaDefecto = dto.MonedaDefecto.ToUpperInvariant();
        tienda.ZonaHoraria = dto.ZonaHoraria;
        tienda.PoliticaDevoluciones = dto.PoliticaDevoluciones;
        tienda.TiempoPreparacionHoras = dto.TiempoPreparacionHoras;
    }

    private static TiendaResponseDto ToDto(Tienda t) => new(
        t.TiendaId, t.EmpresaId, t.SucursalPrincipalId, t.NombreTienda, t.Slug, t.Descripcion,
        t.LogoUrl, t.BannerUrl, t.MonedaDefecto, t.ZonaHoraria, t.PoliticaDevoluciones,
        t.TiempoPreparacionHoras, t.CalificacionPromedio, t.Estado, t.CreadoEn);
}