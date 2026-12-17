using Backend.Data;
using Backend.Modules.PedidosPromociones.DTOs;
using Backend.Modules.PedidosPromociones.Entities;
using Backend.Modules.PedidosPromociones.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PedidosPromociones.Controllers;

[ApiController]
[Route("api/[controller]")]
[PedidosAuthorize]
public class PedidosDetallesController : ControllerBase
{
    private readonly AppDbContext _context;

    public PedidosDetallesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("subpedido/{pedidoEmpresaId:long}")]
    public async Task<ActionResult<IEnumerable<PedidoDetalle>>> GetBySubpedido(
        long pedidoEmpresaId,
        CancellationToken cancellationToken)
    {
        var subpedidoInfo = await _context.PedidosEmpresas
            .AsNoTracking()
            .Where(pe => pe.PedidoEmpresaId == pedidoEmpresaId)
            .Select(pe => new { pe.TiendaId, PedidoUsuarioId = pe.Pedido.UsuarioId })
            .FirstOrDefaultAsync(cancellationToken);

        if (subpedidoInfo is null)
            return NotFound(new { mensaje = $"Sub-pedido con ID {pedidoEmpresaId} no encontrado." });

        var currentUser = HttpContext.GetPedidosAuthUser()!;
        if (!currentUser.EsAdmin
            && subpedidoInfo.PedidoUsuarioId != currentUser.UsuarioId
            && !currentUser.TiendasIds.Contains(subpedidoInfo.TiendaId))
        {
            return PedidosAuthHelper.ForbiddenResult("No tienes permiso para acceder a los detalles de este sub-pedido.");
        }

        var detalles = await _context.PedidosDetalles
            .AsNoTracking()
            .Where(d => d.PedidoEmpresaId == pedidoEmpresaId)
            .ToListAsync(cancellationToken);

        return Ok(detalles);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PedidoDetalle>> GetById(long id, CancellationToken cancellationToken)
    {
        var resultado = await _context.PedidosDetalles
            .AsNoTracking()
            .Where(d => d.PedidoDetalleId == id)
            .Select(d => new
            {
                Detalle = d,
                d.PedidoEmpresa.TiendaId,
                PedidoUsuarioId = d.PedidoEmpresa.Pedido.UsuarioId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (resultado is null)
            return NotFound(new { mensaje = $"Detalle con ID {id} no encontrado." });

        var currentUser = HttpContext.GetPedidosAuthUser()!;
        if (!currentUser.EsAdmin
            && resultado.PedidoUsuarioId != currentUser.UsuarioId
            && !currentUser.TiendasIds.Contains(resultado.TiendaId))
        {
            return PedidosAuthHelper.ForbiddenResult("No tienes permiso para acceder a este detalle de pedido.");
        }

        return Ok(resultado.Detalle);
    }

    [HttpPost]
    public async Task<ActionResult<PedidoDetalle>> Create(
        [FromBody] CrearDetalleIndividualDto input,
        CancellationToken cancellationToken)
    {
        var subpedido = await _context.PedidosEmpresas
            .Include(pe => pe.Detalles)
            .Include(pe => pe.PromocionTienda)
            .Include(pe => pe.Pedido)
                .ThenInclude(p => p.PedidosEmpresas)
            .Include(pe => pe.Pedido)
                .ThenInclude(p => p.Promocion)
            .FirstOrDefaultAsync(pe => pe.PedidoEmpresaId == input.PedidoEmpresaId, cancellationToken);

        if (subpedido is null)
            return NotFound(new { mensaje = $"Sub-pedido con ID {input.PedidoEmpresaId} no encontrado." });

        var currentUser = HttpContext.GetPedidosAuthUser()!;
        if (!currentUser.EsAdmin
            && subpedido.Pedido.UsuarioId != currentUser.UsuarioId
            && !currentUser.TiendasIds.Contains(subpedido.TiendaId))
        {
            return PedidosAuthHelper.ForbiddenResult("No tienes permiso para agregar detalles a este sub-pedido.");
        }

        var (valido, errDet, detalle) = PedidosPromocionesHelper.ConstruirDetalle(input);
        if (!valido || detalle is null)
            return BadRequest(new { mensaje = errDet });

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        subpedido.Detalles.Add(detalle);

        var subtotalSub = subpedido.Detalles.Sum(d => d.SubtotalLinea);
        if (subpedido.PromocionTienda is not null)
        {
            subpedido.Descuento = PedidosPromocionesHelper.CalcularDescuentoPromocion(
                subpedido.PromocionTienda,
                subtotalSub,
                subpedido.CostoEnvio);
        }

        PedidosPromocionesHelper.RecalcularMontosSubpedido(subpedido);
        PedidosEmpresasController.RecalcularTotalesPedido(subpedido.Pedido);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = detalle.PedidoDetalleId }, detalle);
    }
}
