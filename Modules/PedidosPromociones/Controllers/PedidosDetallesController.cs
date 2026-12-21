using Backend.Data;
using Backend.Modules.PedidosPromociones.DTOs;
using Backend.Modules.PedidosPromociones.Services;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PedidosPromociones.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize]
public class PedidosDetallesController : ControllerBase
{
    private readonly AppDbContext _context;

    public PedidosDetallesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("subpedido/{pedidoEmpresaId:long}")]
    public async Task<ActionResult<IEnumerable<PedidoDetalleResponseDto>>> GetBySubpedido(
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

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma
            && subpedidoInfo.PedidoUsuarioId != currentUser.UsuarioId
            && !currentUser.TiendasIds.Contains(subpedidoInfo.TiendaId))
        {
            return AuthHelper.ForbiddenResult("No tienes permiso para acceder a los detalles de este sub-pedido.");
        }

        var detalles = await _context.PedidosDetalles
            .AsNoTracking()
            .Where(d => d.PedidoEmpresaId == pedidoEmpresaId)
            .OrderBy(d => d.PedidoDetalleId)
            .ToListAsync(cancellationToken);

        return Ok(detalles.Select(PedidosPromocionesHelper.ToDetalleDto));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PedidoDetalleResponseDto>> GetById(long id, CancellationToken cancellationToken)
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

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma
            && resultado.PedidoUsuarioId != currentUser.UsuarioId
            && !currentUser.TiendasIds.Contains(resultado.TiendaId))
        {
            return AuthHelper.ForbiddenResult("No tienes permiso para acceder a este detalle de pedido.");
        }

        return Ok(PedidosPromocionesHelper.ToDetalleDto(resultado.Detalle));
    }

    [HttpPost]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<PedidoDetalleResponseDto>> Create(
        [FromBody] CrearDetalleIndividualDto input,
        CancellationToken cancellationToken)
    {
        var subpedido = await _context.PedidosEmpresas
            .Include(pe => pe.Tienda)
            .Include(pe => pe.Detalles)
            .Include(pe => pe.PromocionTienda)
            .Include(pe => pe.Pedido)
                .ThenInclude(p => p.PedidosEmpresas)
            .Include(pe => pe.Pedido)
                .ThenInclude(p => p.Promocion)
            .FirstOrDefaultAsync(pe => pe.PedidoEmpresaId == input.PedidoEmpresaId, cancellationToken);

        if (subpedido is null)
            return NotFound(new { mensaje = $"Sub-pedido con ID {input.PedidoEmpresaId} no encontrado." });

        var varianteTiendaId = await _context.ProductosVariantes
            .AsNoTracking()
            .Where(v => v.VarianteId == input.VarianteId)
            .Select(v => (long?)v.Producto.TiendaId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!varianteTiendaId.HasValue)
            return NotFound(new { mensaje = $"Variante con ID {input.VarianteId} no encontrada." });

        if (varianteTiendaId.Value != subpedido.TiendaId)
            return BadRequest(new { mensaje = $"La variante {input.VarianteId} no pertenece a la tienda {subpedido.TiendaId}." });

        if (input.AlmacenId.HasValue)
        {
            var almacenEmpresaId = await _context.Almacenes
                .AsNoTracking()
                .Where(a => a.AlmacenId == input.AlmacenId.Value)
                .Select(a => (long?)a.EmpresaId)
                .FirstOrDefaultAsync(cancellationToken);

            if (!almacenEmpresaId.HasValue)
                return NotFound(new { mensaje = $"Almacén con ID {input.AlmacenId.Value} no encontrado." });

            if (almacenEmpresaId.Value != subpedido.Tienda.EmpresaId)
                return BadRequest(new { mensaje = $"El almacén {input.AlmacenId.Value} no pertenece a la empresa de la tienda {subpedido.TiendaId}." });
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

        return CreatedAtAction(nameof(GetById), new { id = detalle.PedidoDetalleId }, PedidosPromocionesHelper.ToDetalleDto(detalle));
    }
}
