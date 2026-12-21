using Backend.Data;
using Backend.Modules.PedidosPromociones.DTOs;
using Backend.Modules.PedidosPromociones.Entities;
using Backend.Modules.PedidosPromociones.Services;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PedidosPromociones.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize]
public class PedidosEmpresasController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly OrderWorkflowService _workflowService;

    public PedidosEmpresasController(AppDbContext context, OrderWorkflowService workflowService)
    {
        _context = context;
        _workflowService = workflowService;
    }

    [HttpGet("pedido/{pedidoId:long}")]
    public async Task<ActionResult<IEnumerable<PedidoEmpresaResponseDto>>> GetByPedido(
        long pedidoId,
        CancellationToken cancellationToken)
    {
        var pedidoInfo = await _context.Pedidos
            .AsNoTracking()
            .Where(p => p.PedidoId == pedidoId)
            .Select(p => new { p.PedidoId, p.UsuarioId })
            .FirstOrDefaultAsync(cancellationToken);

        if (pedidoInfo is null)
            return NotFound(new { mensaje = $"Pedido con ID {pedidoId} no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;
        var query = ConsultaSubpedidoCompleta()
            .Where(pe => pe.PedidoId == pedidoId);

        if (!currentUser.EsAdminPlataforma && pedidoInfo.UsuarioId != currentUser.UsuarioId)
        {
            if (currentUser.TiendasIds.Count == 0)
                return AuthHelper.ForbiddenResult("No tienes permiso para consultar los sub-pedidos de este pedido.");

            query = query.Where(pe => currentUser.TiendasIds.Contains(pe.TiendaId));
        }

        var subpedidos = await query.ToListAsync(cancellationToken);

        if (!currentUser.EsAdminPlataforma && pedidoInfo.UsuarioId != currentUser.UsuarioId && subpedidos.Count == 0)
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los sub-pedidos de este pedido.");

        return Ok(subpedidos.Select(PedidosPromocionesHelper.ToSubpedidoDto));
    }

    [HttpGet("tienda/{tiendaId:long}")]
    public async Task<ActionResult<IEnumerable<PedidoEmpresaResponseDto>>> GetByTienda(
        long tiendaId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarTienda(tiendaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los sub-pedidos de esta tienda.");

        var subpedidos = await ConsultaSubpedidoCompleta()
            .Where(pe => pe.TiendaId == tiendaId)
            .OrderByDescending(pe => pe.CreadoEn)
            .ToListAsync(cancellationToken);

        return Ok(subpedidos.Select(PedidosPromocionesHelper.ToSubpedidoDto));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PedidoEmpresaResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var subpedido = await ConsultaSubpedidoCompleta()
            .FirstOrDefaultAsync(pe => pe.PedidoEmpresaId == id, cancellationToken);

        if (subpedido is null)
            return NotFound(new { mensaje = $"Sub-pedido con ID {id} no encontrado." });

        var pedidoUsuarioId = await _context.Pedidos
            .AsNoTracking()
            .Where(p => p.PedidoId == subpedido.PedidoId)
            .Select(p => p.UsuarioId)
            .FirstOrDefaultAsync(cancellationToken);

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma
            && pedidoUsuarioId != currentUser.UsuarioId
            && !currentUser.TiendasIds.Contains(subpedido.TiendaId))
        {
            return AuthHelper.ForbiddenResult("No tienes permiso para acceder a este sub-pedido.");
        }

        return Ok(PedidosPromocionesHelper.ToSubpedidoDto(subpedido));
    }

    [HttpPost]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<PedidoEmpresaResponseDto>> Create(
        [FromBody] CrearSubpedidoIndividualDto input,
        CancellationToken cancellationToken)
    {
        if (input.Detalles.Count == 0)
            return BadRequest(new { mensaje = "El sub-pedido debe incluir al menos un detalle." });

        if (input.CostoEnvio < 0)
            return BadRequest(new { mensaje = "El costo de envío no puede ser negativo." });

        var pedido = await _context.Pedidos
            .Include(p => p.PedidosEmpresas)
            .Include(p => p.Promocion)
            .FirstOrDefaultAsync(p => p.PedidoId == input.PedidoId, cancellationToken);

        if (pedido is null)
            return NotFound(new { mensaje = $"Pedido con ID {input.PedidoId} no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;

        var tiendaDuplicada = pedido.PedidosEmpresas.Any(pe => pe.TiendaId == input.TiendaId);
        if (tiendaDuplicada)
            return Conflict(new { mensaje = $"El pedido {input.PedidoId} ya tiene un sub-pedido para la tienda {input.TiendaId}." });

        var tiendaInfo = await _context.Tiendas
            .AsNoTracking()
            .Where(t => t.TiendaId == input.TiendaId)
            .Select(t => new { t.TiendaId, t.EmpresaId, t.Estado, TasaComisionBase = t.Empresa.TasaComisionBase })
            .FirstOrDefaultAsync(cancellationToken);

        if (tiendaInfo is null)
            return NotFound(new { mensaje = $"Tienda con ID {input.TiendaId} no encontrada." });

        if (tiendaInfo.Estado != "ACTIVA")
            return BadRequest(new { mensaje = $"La tienda {input.TiendaId} no se encuentra activa." });

        var varianteIdsSolicitadas = input.Detalles
            .Select(d => d.VarianteId)
            .Distinct()
            .ToList();

        var variantesPorId = await _context.ProductosVariantes
            .AsNoTracking()
            .Where(v => varianteIdsSolicitadas.Contains(v.VarianteId))
            .Select(v => new
            {
                v.VarianteId,
                v.Sku,
                v.Precio,
                v.Activa,
                ProductoNombre = v.Producto.Nombre,
                ProductoEstado = v.Producto.Estado,
                v.Producto.TiendaId
            })
            .ToDictionaryAsync(v => v.VarianteId, cancellationToken);

        var almacenIdsSolicitados = input.Detalles
            .Where(d => d.AlmacenId.HasValue)
            .Select(d => d.AlmacenId!.Value)
            .Distinct()
            .ToList();

        var almacenesEmpresaPorId = almacenIdsSolicitados.Count == 0
            ? new Dictionary<long, long>()
            : await _context.Almacenes
                .AsNoTracking()
                .Where(a => almacenIdsSolicitados.Contains(a.AlmacenId))
                .Select(a => new { a.AlmacenId, a.EmpresaId })
                .ToDictionaryAsync(a => a.AlmacenId, a => a.EmpresaId, cancellationToken);

        var estado = await _context.EstadosPedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EstadoId == input.EstadoId, cancellationToken);

        if (estado is null)
            return NotFound(new { mensaje = $"Estado de pedido con ID {input.EstadoId} no encontrado." });

        if (estado.Ambito != "SUBPEDIDO" && estado.Ambito != "AMBOS")
            return BadRequest(new { mensaje = $"El estado '{estado.Codigo}' no aplica al ámbito SUBPEDIDO." });

        if (input.UsuarioCambioId.HasValue)
        {
            var usuarioExiste = await _context.Usuarios
                .AnyAsync(u => u.UsuarioId == input.UsuarioCambioId.Value, cancellationToken);

            if (!usuarioExiste)
                return NotFound(new { mensaje = $"Usuario con ID {input.UsuarioCambioId.Value} no encontrado." });
        }

        var ahora = DateTime.UtcNow;
        var subpedido = new PedidoEmpresa
        {
            PedidoId = input.PedidoId,
            TiendaId = input.TiendaId,
            EstadoId = input.EstadoId,
            PromocionTiendaId = input.PromocionTiendaId,
            CostoEnvio = input.CostoEnvio,
            PorcentajeComisionAplicado = tiendaInfo.TasaComisionBase,
            CreadoEn = ahora
        };

        foreach (var detDto in input.Detalles)
        {
            if (!variantesPorId.TryGetValue(detDto.VarianteId, out var variante))
                return NotFound(new { mensaje = $"Variante con ID {detDto.VarianteId} no encontrada." });

            if (variante.TiendaId != input.TiendaId)
                return BadRequest(new { mensaje = $"La variante {detDto.VarianteId} no pertenece a la tienda {input.TiendaId}." });

            if (!variante.Activa || variante.ProductoEstado != "PUBLICADO")
                return BadRequest(new { mensaje = $"La variante {variante.Sku} no se encuentra activa y publicada." });

            if (detDto.AlmacenId.HasValue)
            {
                if (!almacenesEmpresaPorId.TryGetValue(detDto.AlmacenId.Value, out var empresaIdAlmacen))
                    return NotFound(new { mensaje = $"Almacén con ID {detDto.AlmacenId.Value} no encontrado." });

                if (empresaIdAlmacen != tiendaInfo.EmpresaId)
                    return BadRequest(new { mensaje = $"El almacén {detDto.AlmacenId.Value} no pertenece a la empresa de la tienda {input.TiendaId}." });
            }

            detDto.NombreProducto = variante.ProductoNombre;
            detDto.Sku = variante.Sku;
            detDto.PrecioUnitario = variante.Precio;

            var (valido, errDet, detalle) = PedidosPromocionesHelper.ConstruirDetalle(detDto);
            if (!valido || detalle is null)
                return BadRequest(new { mensaje = errDet });

            subpedido.Detalles.Add(detalle);
        }

        var subtotalSub = subpedido.Detalles.Sum(d => d.SubtotalLinea);

        if (input.PromocionTiendaId.HasValue)
        {
            var promoTienda = await _context.Promociones
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PromocionId == input.PromocionTiendaId.Value, cancellationToken);

            if (promoTienda is null)
                return NotFound(new { mensaje = $"Promoción de tienda con ID {input.PromocionTiendaId.Value} no encontrada." });

            var (promoValida, errPromo) = PedidosPromocionesHelper.ValidarPromocionParaUso(
                promoTienda,
                subtotalSub,
                input.TiendaId,
                ahora);

            if (!promoValida)
                return BadRequest(new { mensaje = errPromo });

            subpedido.Descuento = PedidosPromocionesHelper.CalcularDescuentoPromocion(
                promoTienda,
                subtotalSub,
                subpedido.CostoEnvio);
        }

        PedidosPromocionesHelper.RecalcularMontosSubpedido(subpedido);

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        if (input.PromocionTiendaId.HasValue)
        {
            var incrementado = await PedidosPromocionesHelper.TryIncrementarUsoPromocionAsync(
                _context,
                input.PromocionTiendaId.Value,
                ahora,
                cancellationToken);

            if (!incrementado)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Conflict(new { mensaje = "La promoción de tienda no está vigente o agotó sus usos máximos." });
            }
        }

        pedido.PedidosEmpresas.Add(subpedido);
        RecalcularTotalesPedido(pedido);

        await _context.SaveChangesAsync(cancellationToken);

        var usuarioCambioId = input.UsuarioCambioId ?? currentUser.UsuarioId;

        _context.HistorialPedidos.Add(new HistorialPedido
        {
            PedidoId = pedido.PedidoId,
            PedidoEmpresaId = subpedido.PedidoEmpresaId,
            EstadoAnteriorId = null,
            EstadoNuevoId = subpedido.EstadoId,
            UsuarioCambioId = usuarioCambioId,
            Comentario = string.IsNullOrWhiteSpace(input.Comentario)
                ? $"Creación de sub-pedido para tienda {subpedido.TiendaId}."
                : input.Comentario.Trim(),
            FechaCambio = ahora
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var creado = await ConsultaSubpedidoCompleta()
            .FirstAsync(pe => pe.PedidoEmpresaId == subpedido.PedidoEmpresaId, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = subpedido.PedidoEmpresaId }, PedidosPromocionesHelper.ToSubpedidoDto(creado));
    }

    [HttpPatch("{id:long}/estado")]
    public async Task<ActionResult<PedidoEmpresaResponseDto>> UpdateEstado(
        long id,
        [FromBody] ActualizarEstadoPedidoDto input,
        CancellationToken cancellationToken)
    {
        var subpedido = await _context.PedidosEmpresas
            .Include(pe => pe.Estado)
            .FirstOrDefaultAsync(pe => pe.PedidoEmpresaId == id, cancellationToken);

        if (subpedido is null)
            return NotFound(new { mensaje = $"Sub-pedido con ID {id} no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarTienda(subpedido.TiendaId))
        {
            return AuthHelper.ForbiddenResult("Solo la tienda vendedora o un administrador de plataforma pueden actualizar el estado de este sub-pedido.");
        }

        if (input.UsuarioCambioId.HasValue && input.UsuarioCambioId.Value != currentUser.UsuarioId && !currentUser.EsAdminPlataforma)
            return AuthHelper.ForbiddenResult("No puedes registrar cambios de estado a nombre de otro usuario.");

        var estadoNuevo = await _context.EstadosPedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EstadoId == input.EstadoNuevoId, cancellationToken);

        if (estadoNuevo is null)
            return NotFound(new { mensaje = $"Estado de pedido con ID {input.EstadoNuevoId} no encontrado." });

        if (estadoNuevo.Ambito != "SUBPEDIDO" && estadoNuevo.Ambito != "AMBOS")
            return BadRequest(new { mensaje = $"El estado '{estadoNuevo.Codigo}' no aplica al ámbito SUBPEDIDO." });

        if (input.UsuarioCambioId.HasValue)
        {
            var usuarioExiste = await _context.Usuarios
                .AnyAsync(u => u.UsuarioId == input.UsuarioCambioId.Value, cancellationToken);

            if (!usuarioExiste)
                return NotFound(new { mensaje = $"Usuario con ID {input.UsuarioCambioId.Value} no encontrado." });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var usuarioCambioId = input.UsuarioCambioId ?? currentUser.UsuarioId;
        var ahora = DateTime.UtcNow;

        if (OrderWorkflowService.EsEstadoCancelado(estadoNuevo.Codigo)
            && !OrderWorkflowService.EsEstadoCancelado(subpedido.Estado.Codigo))
        {
            var libRes = await _workflowService.LiberarReservaPorCancelacionSubpedidoAsync(
                subpedido,
                subpedido.Estado.Codigo,
                usuarioCambioId,
                cancellationToken);

            if (!libRes.Exito)
            {
                await transaction.RollbackAsync(cancellationToken);
                return StatusCode(libRes.StatusCode, new { mensaje = libRes.MensajeError });
            }
        }

        var estadoAnteriorId = subpedido.EstadoId;
        subpedido.EstadoId = input.EstadoNuevoId;
        subpedido.Estado = estadoNuevo;

        _context.HistorialPedidos.Add(new HistorialPedido
        {
            PedidoId = subpedido.PedidoId,
            PedidoEmpresaId = subpedido.PedidoEmpresaId,
            EstadoAnteriorId = estadoAnteriorId,
            EstadoNuevoId = input.EstadoNuevoId,
            UsuarioCambioId = usuarioCambioId,
            Comentario = input.Comentario?.Trim(),
            FechaCambio = ahora
        });

        await _context.SaveChangesAsync(cancellationToken);

        await _workflowService.SincronizarPedidoPadreTrasCambioSubpedidoAsync(
            subpedido.PedidoId,
            usuarioCambioId,
            ahora,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var actualizado = await ConsultaSubpedidoCompleta()
            .FirstAsync(pe => pe.PedidoEmpresaId == id, cancellationToken);

        return Ok(PedidosPromocionesHelper.ToSubpedidoDto(actualizado));
    }

    internal static void RecalcularTotalesPedido(Pedido pedido)
    {
        pedido.Subtotal = pedido.PedidosEmpresas.Sum(s => s.Subtotal);
        pedido.CostoEnvioTotal = pedido.PedidosEmpresas.Sum(s => s.CostoEnvio);
        pedido.ImpuestosTotal = pedido.PedidosEmpresas.Sum(s => s.Impuestos);

        var descuentoTiendas = pedido.PedidosEmpresas.Sum(s => s.Descuento);
        var descuentoGlobal = 0.00m;

        if (pedido.Promocion is not null)
        {
            var baseParaGlobal = Math.Max(0.00m, pedido.Subtotal - descuentoTiendas);
            descuentoGlobal = PedidosPromocionesHelper.CalcularDescuentoPromocion(
                pedido.Promocion,
                baseParaGlobal,
                pedido.CostoEnvioTotal);
        }

        pedido.DescuentoTotal = Math.Round(descuentoTiendas + descuentoGlobal, 2, MidpointRounding.AwayFromZero);
        pedido.TotalGeneral = Math.Round(
            Math.Max(0.00m, pedido.Subtotal + pedido.CostoEnvioTotal - pedido.DescuentoTotal) + pedido.ImpuestosTotal,
            2,
            MidpointRounding.AwayFromZero);
    }

    private IQueryable<PedidoEmpresa> ConsultaSubpedidoCompleta() =>
        _context.PedidosEmpresas
            .AsNoTracking()
            .Include(pe => pe.Estado)
            .Include(pe => pe.Tienda)
            .Include(pe => pe.PromocionTienda)
            .Include(pe => pe.Detalles)
            .Include(pe => pe.HistorialPedidos)
                .ThenInclude(h => h.EstadoAnterior)
            .Include(pe => pe.HistorialPedidos)
                .ThenInclude(h => h.EstadoNuevo)
            .AsSplitQuery();
}
