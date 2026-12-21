using Backend.Data;
using Backend.Modules.InventarioCompra.DTOs;
using Backend.Modules.InventarioCompra.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.InventarioCompra.Controllers;

[ApiController]
[Route("api/listas-deseos")]
[AppAuthorize]
public class ListasDeseosController : ControllerBase
{
    private readonly AppDbContext _context;

    public ListasDeseosController(AppDbContext context) => _context = context;

    private long UsuarioId => HttpContext.GetAuthUser()!.UsuarioId;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ListaDeseoResponseDto>>> GetMia(CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;
        var deseos = await ConsultaDeseosEnriquecidos()
            .Where(l => l.UsuarioId == usuarioId)
            .OrderByDescending(l => l.CreadoEn)
            .ToListAsync(cancellationToken);

        var varianteIds = deseos.Select(d => d.VarianteId).Distinct().ToList();
        var stockPorVariante = varianteIds.Count == 0
            ? new Dictionary<long, int>()
            : await _context.Inventarios
                .AsNoTracking()
                .Where(i => varianteIds.Contains(i.VarianteId) && i.Almacen.Activo)
                .GroupBy(i => i.VarianteId)
                .Select(g => new { VarianteId = g.Key, Stock = g.Sum(i => i.StockDisponible) })
                .ToDictionaryAsync(x => x.VarianteId, x => x.Stock, cancellationToken);

        return Ok(deseos.Select(l => ToDto(l, stockPorVariante.GetValueOrDefault(l.VarianteId, 0))));
    }

    [HttpPost]
    public async Task<ActionResult<ListaDeseoResponseDto>> Agregar(
        AgregarDeseoDto dto,
        CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;

        if (!await _context.ProductosVariantes.AnyAsync(v => v.VarianteId == dto.VarianteId, cancellationToken))
            return NotFound(new { mensaje = "Variante no encontrada." });

        if (await _context.ListasDeseos.AnyAsync(
                l => l.UsuarioId == usuarioId && l.VarianteId == dto.VarianteId, cancellationToken))
            return Conflict(new { mensaje = "La variante ya está en tu lista de deseos." });

        var deseo = new ListaDeseo
        {
            UsuarioId = usuarioId,
            VarianteId = dto.VarianteId,
            CreadoEn = DateTime.UtcNow
        };
        _context.ListasDeseos.Add(deseo);
        await _context.SaveChangesAsync(cancellationToken);

        var creado = await ConsultaDeseosEnriquecidos()
            .FirstAsync(l => l.ListaDeseoId == deseo.ListaDeseoId, cancellationToken);

        var stock = await _context.Inventarios
            .AsNoTracking()
            .Where(i => i.VarianteId == dto.VarianteId && i.Almacen.Activo)
            .SumAsync(i => (int?)i.StockDisponible, cancellationToken) ?? 0;

        return StatusCode(StatusCodes.Status201Created, ToDto(creado, stock));
    }

    [HttpDelete("{varianteId:long}")]
    public async Task<IActionResult> Quitar(long varianteId, CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;
        var deseo = await _context.ListasDeseos.FirstOrDefaultAsync(
            l => l.UsuarioId == usuarioId && l.VarianteId == varianteId, cancellationToken);
        if (deseo is null) return NotFound();

        _context.ListasDeseos.Remove(deseo);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<ListaDeseo> ConsultaDeseosEnriquecidos() =>
        _context.ListasDeseos
            .AsNoTracking()
            .Include(l => l.Variante)
                .ThenInclude(v => v.Producto)
                    .ThenInclude(p => p.Tienda)
            .Include(l => l.Variante)
                .ThenInclude(v => v.Producto)
                    .ThenInclude(p => p.ProductosImagenes)
            .AsSplitQuery();

    private static ListaDeseoResponseDto ToDto(ListaDeseo l, int stockDisponible)
    {
        var v = l.Variante;
        var p = v.Producto;
        var t = p.Tienda;
        var imagenUrl = CarritosController.ResolverImagenPrincipal(p.ProductosImagenes, l.VarianteId);
        var disponible = v.Activa && p.Estado == "PUBLICADO" && t.Estado == "ACTIVA" && stockDisponible > 0;

        return new ListaDeseoResponseDto(
            l.ListaDeseoId,
            l.VarianteId,
            p.ProductoId,
            p.Nombre,
            p.Slug,
            v.Sku,
            v.Precio,
            v.PrecioComparacion,
            imagenUrl,
            t.TiendaId,
            t.NombreTienda,
            t.Slug,
            stockDisponible,
            disponible,
            l.CreadoEn);
    }
}
