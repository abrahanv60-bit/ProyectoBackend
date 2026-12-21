using Backend.Data;
using Backend.Modules.InventarioCompra.DTOs;
using Backend.Modules.InventarioCompra.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.InventarioCompra.Controllers;

[ApiController]
[Route("api/movimientos-inventario")]
[AppAuthorize]
public class MovimientosInventarioController : ControllerBase
{
    private readonly AppDbContext _context;

    public MovimientosInventarioController(AppDbContext context) => _context = context;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<MovimientoResponseDto>>> GetAll(
        [FromQuery] long inventarioId,
        CancellationToken cancellationToken)
    {
        if (!await PuedeAcceder(inventarioId, cancellationToken))
            return NotFound(new { mensaje = "Inventario no encontrado." });

        var lista = await _context.MovimientosInventario.AsNoTracking()
            .Where(m => m.InventarioId == inventarioId)
            .OrderByDescending(m => m.CreadoEn)
            .ToListAsync(cancellationToken);

        return Ok(lista.Select(ToDto));
    }

    [HttpPost]
    public async Task<ActionResult<MovimientoResponseDto>> Create(
        CrearMovimientoDto dto,
        CancellationToken cancellationToken)
    {
        if (dto.Cantidad == 0 || (dto.Cantidad < 0 && dto.TipoMovimiento != "AJUSTE"))
            return BadRequest(new { mensaje = "La cantidad debe ser positiva (AJUSTE admite negativos)." });

        if (!await PuedeAcceder(dto.InventarioId, cancellationToken))
            return NotFound(new { mensaje = "Inventario no encontrado." });

        // Cuánto cambia el stock disponible y el reservado según el tipo.
        var (disponible, reservado) = dto.TipoMovimiento switch
        {
            "SALIDA" => (-dto.Cantidad, 0),
            "RESERVA" => (-dto.Cantidad, dto.Cantidad),
            "LIBERACION" => (dto.Cantidad, -dto.Cantidad),
            "DESPACHO" => (0, -dto.Cantidad),
            _ => (dto.Cantidad, 0) // ENTRADA, AJUSTE, DEVOLUCION
        };

        await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);

        // La condición va dentro del UPDATE: evita stock negativo aunque lleguen dos peticiones a la vez.
        var filas = await _context.Inventarios
            .Where(i => i.InventarioId == dto.InventarioId
                && i.StockDisponible + disponible >= 0
                && i.StockReservado + reservado >= 0)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.StockDisponible, i => i.StockDisponible + disponible)
                .SetProperty(i => i.StockReservado, i => i.StockReservado + reservado)
                .SetProperty(i => i.ActualizadoEn, DateTime.UtcNow), cancellationToken);

        if (filas == 0) return Conflict(new { mensaje = "Stock insuficiente para este movimiento." });

        var stockNuevo = await _context.Inventarios.AsNoTracking()
            .Where(i => i.InventarioId == dto.InventarioId)
            .Select(i => i.StockDisponible)
            .FirstAsync(cancellationToken);

        var movimiento = new MovimientoInventario
        {
            InventarioId = dto.InventarioId,
            UsuarioId = HttpContext.GetAuthUser()!.UsuarioId,
            TipoMovimiento = dto.TipoMovimiento,
            Cantidad = dto.Cantidad,
            StockAnterior = stockNuevo - disponible,
            StockNuevo = stockNuevo,
            ReferenciaTipo = dto.ReferenciaTipo,
            ReferenciaId = dto.ReferenciaId,
            Motivo = dto.Motivo,
            CreadoEn = DateTime.UtcNow
        };
        _context.MovimientosInventario.Add(movimiento);
        await _context.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created, ToDto(movimiento));
    }

    private Task<bool> PuedeAcceder(long inventarioId, CancellationToken cancellationToken)
    {
        var user = HttpContext.GetAuthUser()!;
        return _context.Inventarios.AnyAsync(
            i => i.InventarioId == inventarioId
                && (user.EsAdminPlataforma || user.EmpresasIds.Contains(i.Almacen.EmpresaId)),
            cancellationToken);
    }

    private static MovimientoResponseDto ToDto(MovimientoInventario m) => new(
        m.MovimientoId, m.InventarioId, m.UsuarioId, m.TipoMovimiento, m.Cantidad,
        m.StockAnterior, m.StockNuevo, m.ReferenciaTipo, m.ReferenciaId, m.Motivo, m.CreadoEn);
}