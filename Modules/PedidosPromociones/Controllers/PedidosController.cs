using System.Text.Json;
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
public class PedidosController : ControllerBase
{
    private readonly AppDbContext _context;

    public PedidosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Pedido>>> GetAll(
        [FromQuery] long? usuarioId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetPedidosAuthUser()!;
        var query = _context.Pedidos
            .AsNoTracking()
            .Include(p => p.Estado)
            .AsQueryable();

        if (!currentUser.EsAdmin)
        {
            if (usuarioId.HasValue && usuarioId.Value != currentUser.UsuarioId)
                return PedidosAuthHelper.ForbiddenResult("No tienes permiso para consultar los pedidos de otro usuario.");

            if (usuarioId.HasValue)
            {
                query = query.Where(p => p.UsuarioId == currentUser.UsuarioId);
            }
            else
            {
                query = query.Where(p => p.UsuarioId == currentUser.UsuarioId
                    || p.PedidosEmpresas.Any(pe => currentUser.TiendasIds.Contains(pe.TiendaId)));
            }
        }
        else if (usuarioId.HasValue)
        {
            query = query.Where(p => p.UsuarioId == usuarioId.Value);
        }

        var pedidos = await query
            .OrderByDescending(p => p.CreadoEn)
            .ToListAsync(cancellationToken);

        return Ok(pedidos);
    }

    [HttpGet("usuario/{usuarioId:long}")]
    public async Task<ActionResult<IEnumerable<Pedido>>> GetByUsuario(
        long usuarioId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetPedidosAuthUser()!;
        if (!currentUser.EsAdmin && usuarioId != currentUser.UsuarioId)
            return PedidosAuthHelper.ForbiddenResult("No tienes permiso para consultar los pedidos de otro usuario.");

        var usuarioExiste = await _context.Usuarios
            .AnyAsync(u => u.UsuarioId == usuarioId, cancellationToken);

        if (!usuarioExiste)
            return NotFound(new { mensaje = $"Usuario con ID {usuarioId} no encontrado." });

        var pedidos = await _context.Pedidos
            .AsNoTracking()
            .Include(p => p.Estado)
            .Include(p => p.PedidosEmpresas)
            .Where(p => p.UsuarioId == usuarioId)
            .OrderByDescending(p => p.CreadoEn)
            .ToListAsync(cancellationToken);

        return Ok(pedidos);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Pedido>> GetById(long id, CancellationToken cancellationToken)
    {
        var pedido = await _context.Pedidos
            .AsNoTracking()
            .Include(p => p.Estado)
            .Include(p => p.Promocion)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Estado)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Detalles)
            .Include(p => p.HistorialPedidos.OrderBy(h => h.FechaCambio))
                .ThenInclude(h => h.EstadoAnterior)
            .Include(p => p.HistorialPedidos)
                .ThenInclude(h => h.EstadoNuevo)
            .FirstOrDefaultAsync(p => p.PedidoId == id, cancellationToken);

        if (pedido is null)
            return NotFound(new { mensaje = $"Pedido con ID {id} no encontrado." });

        var currentUser = HttpContext.GetPedidosAuthUser()!;
        var tieneAcceso = currentUser.EsAdmin
            || pedido.UsuarioId == currentUser.UsuarioId
            || pedido.PedidosEmpresas.Any(pe => currentUser.TiendasIds.Contains(pe.TiendaId));

        if (!tieneAcceso)
            return PedidosAuthHelper.ForbiddenResult("No tienes permiso para acceder a este pedido.");

        return Ok(pedido);
    }

    [HttpPost]
    public async Task<ActionResult<Pedido>> Create(
        [FromBody] CrearPedidoRequestDto input,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetPedidosAuthUser()!;
        var usuarioIdObjetivo = input.UsuarioId <= 0 ? currentUser.UsuarioId : input.UsuarioId;

        if (!currentUser.EsAdmin && usuarioIdObjetivo != currentUser.UsuarioId)
            return PedidosAuthHelper.ForbiddenResult("No puedes crear un pedido a nombre de otro usuario.");

        if (input.Subpedidos.Count == 0)
            return BadRequest(new { mensaje = "El pedido debe incluir al menos un sub-pedido por tienda." });

        if (string.IsNullOrWhiteSpace(input.Moneda) || input.Moneda.Trim().Length != 3)
            return BadRequest(new { mensaje = "La moneda debe tener exactamente 3 caracteres ISO (ej. USD)." });

        try
        {
            using var _ = JsonDocument.Parse(input.DireccionEnvio);
        }
        catch (JsonException)
        {
            return BadRequest(new { mensaje = "DireccionEnvio debe ser un JSON válido." });
        }

        var usuarioExiste = await _context.Usuarios
            .AnyAsync(u => u.UsuarioId == usuarioIdObjetivo, cancellationToken);

        if (!usuarioExiste)
            return NotFound(new { mensaje = $"Usuario con ID {usuarioIdObjetivo} no encontrado." });

        var estadoGlobal = await _context.EstadosPedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EstadoId == input.EstadoId, cancellationToken);

        if (estadoGlobal is null)
            return NotFound(new { mensaje = $"Estado de pedido con ID {input.EstadoId} no encontrado." });

        if (estadoGlobal.Ambito != "GLOBAL" && estadoGlobal.Ambito != "AMBOS")
            return BadRequest(new { mensaje = $"El estado '{estadoGlobal.Codigo}' no aplica al ámbito GLOBAL." });

        var tiendasDuplicadas = input.Subpedidos
            .GroupBy(s => s.TiendaId)
            .Any(g => g.Count() > 1);

        if (tiendasDuplicadas)
            return BadRequest(new { mensaje = "No se permiten sub-pedidos duplicados para la misma tienda en un mismo pedido." });

        var numeroPedido = string.IsNullOrWhiteSpace(input.NumeroPedido)
            ? $"PED-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : input.NumeroPedido.Trim().ToUpperInvariant();

        var numeroExiste = await _context.Pedidos
            .AnyAsync(p => p.NumeroPedido == numeroPedido, cancellationToken);

        if (numeroExiste)
            return Conflict(new { mensaje = $"Ya existe un pedido con el número '{numeroPedido}'." });

        var ahora = DateTime.UtcNow;
        var promocionesAIncrementar = new HashSet<long>();
        var subpedidosEntidad = new List<PedidoEmpresa>();

        foreach (var subDto in input.Subpedidos)
        {
            if (subDto.CostoEnvio < 0)
                return BadRequest(new { mensaje = $"El costo de envío de la tienda {subDto.TiendaId} no puede ser negativo." });

            if (subDto.PorcentajeComisionAplicado < 0 || subDto.PorcentajeComisionAplicado > 100)
                return BadRequest(new { mensaje = $"El porcentaje de comisión de la tienda {subDto.TiendaId} debe estar entre 0 y 100." });

            if (subDto.Detalles.Count == 0)
                return BadRequest(new { mensaje = $"El sub-pedido de la tienda {subDto.TiendaId} debe incluir al menos un detalle." });

            var estadoSubpedidoId = subDto.EstadoId ?? input.EstadoId;
            var estadoSubpedido = await _context.EstadosPedidos
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EstadoId == estadoSubpedidoId, cancellationToken);

            if (estadoSubpedido is null)
                return NotFound(new { mensaje = $"Estado de sub-pedido con ID {estadoSubpedidoId} no encontrado." });

            if (estadoSubpedido.Ambito != "SUBPEDIDO" && estadoSubpedido.Ambito != "AMBOS")
                return BadRequest(new { mensaje = $"El estado '{estadoSubpedido.Codigo}' no aplica al ámbito SUBPEDIDO." });

            var subpedido = new PedidoEmpresa
            {
                TiendaId = subDto.TiendaId,
                EstadoId = estadoSubpedidoId,
                PromocionTiendaId = subDto.PromocionTiendaId,
                CostoEnvio = subDto.CostoEnvio,
                PorcentajeComisionAplicado = subDto.PorcentajeComisionAplicado,
                CreadoEn = ahora
            };

            foreach (var detDto in subDto.Detalles)
            {
                var (valido, errDet, detalle) = PedidosPromocionesHelper.ConstruirDetalle(detDto);
                if (!valido || detalle is null)
                    return BadRequest(new { mensaje = errDet });

                subpedido.Detalles.Add(detalle);
            }

            var subtotalSub = subpedido.Detalles.Sum(d => d.SubtotalLinea);

            if (subDto.PromocionTiendaId.HasValue)
            {
                var promoTienda = await _context.Promociones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PromocionId == subDto.PromocionTiendaId.Value, cancellationToken);

                if (promoTienda is null)
                    return NotFound(new { mensaje = $"Promoción de tienda con ID {subDto.PromocionTiendaId.Value} no encontrada." });

                var (promoValida, errPromo) = PedidosPromocionesHelper.ValidarPromocionParaUso(
                    promoTienda,
                    subtotalSub,
                    subDto.TiendaId,
                    ahora);

                if (!promoValida)
                    return BadRequest(new { mensaje = errPromo });

                subpedido.Descuento = PedidosPromocionesHelper.CalcularDescuentoPromocion(
                    promoTienda,
                    subtotalSub,
                    subpedido.CostoEnvio);

                promocionesAIncrementar.Add(promoTienda.PromocionId);
            }

            PedidosPromocionesHelper.RecalcularMontosSubpedido(subpedido);
            subpedidosEntidad.Add(subpedido);
        }

        var subtotalGeneral = subpedidosEntidad.Sum(s => s.Subtotal);
        var costoEnvioGeneral = subpedidosEntidad.Sum(s => s.CostoEnvio);
        var impuestosGeneral = subpedidosEntidad.Sum(s => s.Impuestos);
        var descuentoTiendas = subpedidosEntidad.Sum(s => s.Descuento);
        var descuentoGlobal = 0.00m;

        if (input.PromocionId.HasValue)
        {
            var promoGlobal = await _context.Promociones
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PromocionId == input.PromocionId.Value, cancellationToken);

            if (promoGlobal is null)
                return NotFound(new { mensaje = $"Promoción global con ID {input.PromocionId.Value} no encontrada." });

            var baseParaGlobal = Math.Max(0.00m, subtotalGeneral - descuentoTiendas);
            var (promoValida, errPromo) = PedidosPromocionesHelper.ValidarPromocionParaUso(
                promoGlobal,
                baseParaGlobal,
                null,
                ahora);

            if (!promoValida)
                return BadRequest(new { mensaje = errPromo });

            descuentoGlobal = PedidosPromocionesHelper.CalcularDescuentoPromocion(
                promoGlobal,
                baseParaGlobal,
                costoEnvioGeneral);

            promocionesAIncrementar.Add(promoGlobal.PromocionId);
        }

        var descuentoTotal = Math.Round(descuentoTiendas + descuentoGlobal, 2, MidpointRounding.AwayFromZero);
        var totalGeneral = Math.Round(
            Math.Max(0.00m, subtotalGeneral + costoEnvioGeneral - descuentoTotal) + impuestosGeneral,
            2,
            MidpointRounding.AwayFromZero);

        var pedido = new Pedido
        {
            NumeroPedido = numeroPedido,
            UsuarioId = usuarioIdObjetivo,
            EstadoId = input.EstadoId,
            PromocionId = input.PromocionId,
            DireccionEnvio = input.DireccionEnvio,
            Moneda = input.Moneda.Trim().ToUpperInvariant(),
            Subtotal = subtotalGeneral,
            DescuentoTotal = descuentoTotal,
            CostoEnvioTotal = costoEnvioGeneral,
            ImpuestosTotal = impuestosGeneral,
            TotalGeneral = totalGeneral,
            CreadoEn = ahora,
            PedidosEmpresas = subpedidosEntidad
        };

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        foreach (var promoId in promocionesAIncrementar)
        {
            var incrementado = await PedidosPromocionesHelper.TryIncrementarUsoPromocionAsync(
                _context,
                promoId,
                ahora,
                cancellationToken);

            if (!incrementado)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Conflict(new
                {
                    mensaje = $"La promoción {promoId} ya no está vigente o agotó su límite de usos."
                });
            }
        }

        _context.Pedidos.Add(pedido);
        await _context.SaveChangesAsync(cancellationToken);

        var historialInicial = new List<HistorialPedido>
        {
            new()
            {
                PedidoId = pedido.PedidoId,
                PedidoEmpresaId = null,
                EstadoAnteriorId = null,
                EstadoNuevoId = pedido.EstadoId,
                UsuarioCambioId = currentUser.UsuarioId,
                Comentario = string.IsNullOrWhiteSpace(input.ComentarioInicial)
                    ? "Creación inicial del pedido."
                    : input.ComentarioInicial.Trim(),
                FechaCambio = ahora
            }
        };

        foreach (var sub in pedido.PedidosEmpresas)
        {
            historialInicial.Add(new HistorialPedido
            {
                PedidoId = pedido.PedidoId,
                PedidoEmpresaId = sub.PedidoEmpresaId,
                EstadoAnteriorId = null,
                EstadoNuevoId = sub.EstadoId,
                UsuarioCambioId = currentUser.UsuarioId,
                Comentario = $"Creación inicial del sub-pedido para tienda {sub.TiendaId}.",
                FechaCambio = ahora
            });
        }

        _context.HistorialPedidos.AddRange(historialInicial);
        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = pedido.PedidoId }, pedido);
    }

    [HttpPatch("{id:long}/estado")]
    public async Task<ActionResult<Pedido>> UpdateEstado(
        long id,
        [FromBody] ActualizarEstadoPedidoDto input,
        CancellationToken cancellationToken)
    {
        var pedido = await _context.Pedidos
            .FirstOrDefaultAsync(p => p.PedidoId == id, cancellationToken);

        if (pedido is null)
            return NotFound(new { mensaje = $"Pedido con ID {id} no encontrado." });

        var currentUser = HttpContext.GetPedidosAuthUser()!;
        if (!currentUser.EsAdmin && pedido.UsuarioId != currentUser.UsuarioId)
            return PedidosAuthHelper.ForbiddenResult("No tienes permiso para cambiar el estado de este pedido.");

        if (input.UsuarioCambioId.HasValue && input.UsuarioCambioId.Value != currentUser.UsuarioId && !currentUser.EsAdmin)
            return PedidosAuthHelper.ForbiddenResult("No puedes registrar cambios de estado a nombre de otro usuario.");

        var estadoNuevo = await _context.EstadosPedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EstadoId == input.EstadoNuevoId, cancellationToken);

        if (estadoNuevo is null)
            return NotFound(new { mensaje = $"Estado de pedido con ID {input.EstadoNuevoId} no encontrado." });

        if (estadoNuevo.Ambito != "GLOBAL" && estadoNuevo.Ambito != "AMBOS")
            return BadRequest(new { mensaje = $"El estado '{estadoNuevo.Codigo}' no aplica al ámbito GLOBAL." });

        if (input.UsuarioCambioId.HasValue)
        {
            var usuarioExiste = await _context.Usuarios
                .AnyAsync(u => u.UsuarioId == input.UsuarioCambioId.Value, cancellationToken);

            if (!usuarioExiste)
                return NotFound(new { mensaje = $"Usuario con ID {input.UsuarioCambioId.Value} no encontrado." });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var estadoAnteriorId = pedido.EstadoId;
        pedido.EstadoId = input.EstadoNuevoId;

        var usuarioCambioId = input.UsuarioCambioId ?? currentUser.UsuarioId;

        var historial = new HistorialPedido
        {
            PedidoId = pedido.PedidoId,
            PedidoEmpresaId = null,
            EstadoAnteriorId = estadoAnteriorId,
            EstadoNuevoId = input.EstadoNuevoId,
            UsuarioCambioId = usuarioCambioId,
            Comentario = input.Comentario?.Trim(),
            FechaCambio = DateTime.UtcNow
        };

        _context.HistorialPedidos.Add(historial);
        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(pedido);
    }
}
