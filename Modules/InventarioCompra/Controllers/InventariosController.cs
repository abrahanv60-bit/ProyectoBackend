using Backend.Data;
using Backend.Modules.InventarioCompra.DTOs;
using Backend.Modules.InventarioCompra.Entities;
using Backend.Modules.PedidosPromociones.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.InventarioCompra.Controllers;

[ApiController]
[Route("api/inventarios")]
[PedidosAuthorize]
public class InventariosController : ControllerBase
{
    private readonly AppDbContext _context;

    public InventariosController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<InventarioResponseDto>>> GetAll(
        [FromQuery] long? almacenId,
        [FromQuery] long? varianteId,
        CancellationToken cancellationToken)
    {
        var query = Visibles();
        if (almacenId.HasValue) query = query.Where(i => i.AlmacenId == almacenId.Value);
        if (varianteId.HasValue) query = query.Where(i => i.VarianteId == varianteId.Value);

        var lista = await query.OrderBy(i => i.InventarioId).ToListAsync(cancellationToken);
        return Ok(lista.Select(ToDto));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<InventarioResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var inventario = await Visibles().FirstOrDefaultAsync(i => i.InventarioId == id, cancellationToken);
        return inventario is null ? NotFound() : Ok(ToDto(inventario));
    }

    [HttpPost]
    public async Task<ActionResult<InventarioResponseDto>> Create(
        CrearInventarioDto dto,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetPedidosAuthUser()!;

        var almacen = await _context.Almacenes.AsNoTracking()
            .FirstOrDefaultAsync(a => a.AlmacenId == dto.AlmacenId, cancellationToken);
        if (almacen is null) return NotFound(new { mensaje = "Almacén no encontrado." });
        if (!user.EsAdmin && !user.EmpresasIds.Contains(almacen.EmpresaId))
            return PedidosAuthHelper.ForbiddenResult("El almacén pertenece a otra empresa.");

        // La variante debe ser de un producto de la misma empresa que el almacén.
        var varianteValida = await _context.ProductosVariantes.AnyAsync(
            v => v.VarianteId == dto.VarianteId && v.Producto.Tienda.EmpresaId == almacen.EmpresaId,
            cancellationToken);
        if (!varianteValida)
            return BadRequest(new { mensaje = "La variante no existe o es de otra empresa." });

        var duplicado = await _context.Inventarios.AnyAsync(
            i => i.AlmacenId == dto.AlmacenId && i.VarianteId == dto.VarianteId, cancellationToken);
        if (duplicado)
            return Conflict(new { mensaje = "Ya existe inventario para esa variante en ese almacén." });

        var inventario = new Inventario
        {
            AlmacenId = dto.AlmacenId,
            VarianteId = dto.VarianteId,
            StockMinimo = dto.StockMinimo,
            ActualizadoEn = DateTime.UtcNow
        };
        _context.Inventarios.Add(inventario);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = inventario.InventarioId }, ToDto(inventario));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        ActualizarInventarioDto dto,
        CancellationToken cancellationToken)
    {
        // AsTracking: EF actualizará solo las columnas que cambien, sin pisar el stock.
        var inventario = await Visibles().AsTracking()
            .FirstOrDefaultAsync(i => i.InventarioId == id, cancellationToken);
        if (inventario is null) return NotFound();

        inventario.StockMinimo = dto.StockMinimo;
        inventario.ActualizadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // Un usuario solo ve el inventario de sus empresas; un administrador ve todo.
    private IQueryable<Inventario> Visibles()
    {
        var user = HttpContext.GetPedidosAuthUser()!;
        var query = _context.Inventarios.AsNoTracking();
        return user.EsAdmin ? query : query.Where(i => user.EmpresasIds.Contains(i.Almacen.EmpresaId));
    }

    private static InventarioResponseDto ToDto(Inventario i) => new(
        i.InventarioId, i.AlmacenId, i.VarianteId,
        i.StockDisponible, i.StockReservado, i.StockMinimo, i.ActualizadoEn);
}