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
public class PedidosController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly OrderWorkflowService _workflowService;

    public PedidosController(AppDbContext context, OrderWorkflowService workflowService)
    {
        _context = context;
        _workflowService = workflowService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PedidoResponseDto>>> GetAll(
        [FromQuery] long? usuarioId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var query = ConsultaPedidoResumen().AsQueryable();

        if (!currentUser.EsAdminPlataforma)
        {
            if (usuarioId.HasValue && usuarioId.Value != currentUser.UsuarioId)
                return AuthHelper.ForbiddenResult("No tienes permiso para consultar los pedidos de otro usuario.");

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

        return Ok(pedidos.Select(PedidosPromocionesHelper.ToPedidoDto));
    }

    [HttpGet("usuario/{usuarioId:long}")]
    public async Task<ActionResult<IEnumerable<PedidoResponseDto>>> GetByUsuario(
        long usuarioId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma && usuarioId != currentUser.UsuarioId)
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los pedidos de otro usuario.");

        var usuarioExiste = await _context.Usuarios
            .AnyAsync(u => u.UsuarioId == usuarioId, cancellationToken);

        if (!usuarioExiste)
            return NotFound(new { mensaje = $"Usuario con ID {usuarioId} no encontrado." });

        var pedidos = await ConsultaPedidoResumen()
            .Where(p => p.UsuarioId == usuarioId)
            .OrderByDescending(p => p.CreadoEn)
            .ToListAsync(cancellationToken);

        return Ok(pedidos.Select(PedidosPromocionesHelper.ToPedidoDto));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PedidoResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var pedido = await ConsultaPedidoCompleta()
            .FirstOrDefaultAsync(p => p.PedidoId == id, cancellationToken);

        if (pedido is null)
            return NotFound(new { mensaje = $"Pedido con ID {id} no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;
        var tieneAcceso = currentUser.EsAdminPlataforma
            || pedido.UsuarioId == currentUser.UsuarioId
            || pedido.PedidosEmpresas.Any(pe => currentUser.TiendasIds.Contains(pe.TiendaId));

        if (!tieneAcceso)
            return AuthHelper.ForbiddenResult("No tienes permiso para acceder a este pedido.");

        return Ok(PedidosPromocionesHelper.ToPedidoDto(pedido));
    }

    [HttpPost("checkout")]
    public async Task<ActionResult<PedidoResponseDto>> Checkout(
        [FromBody] CheckoutCarritoRequestDto input,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var result = await _workflowService.CheckoutDesdeCarritoAsync(
            currentUser.UsuarioId,
            input,
            cancellationToken);

        if (!result.Exito || result.Data is null)
            return StatusCode(result.StatusCode, new { mensaje = result.MensajeError });

        return CreatedAtAction(nameof(GetById), new { id = result.Data.PedidoId }, result.Data);
    }

    [HttpPost]
    public async Task<ActionResult<PedidoResponseDto>> Create(
        [FromBody] CrearPedidoRequestDto input,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var usuarioIdObjetivo = input.UsuarioId <= 0 ? currentUser.UsuarioId : input.UsuarioId;

        if (!currentUser.EsAdminPlataforma && usuarioIdObjetivo != currentUser.UsuarioId)
            return AuthHelper.ForbiddenResult("No puedes crear un pedido a nombre de otro usuario.");

        var result = await _workflowService.CrearPedidoDirectoAsync(
            usuarioIdObjetivo,
            currentUser.UsuarioId,
            input,
            cancellationToken);

        if (!result.Exito || result.Data is null)
            return StatusCode(result.StatusCode, new { mensaje = result.MensajeError });

        return CreatedAtAction(nameof(GetById), new { id = result.Data.PedidoId }, result.Data);
    }

    [HttpPost("{id:long}/cancelar")]
    public async Task<ActionResult<PedidoResponseDto>> Cancelar(
        long id,
        [FromBody] CancelarPedidoDto? input,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var result = await _workflowService.CancelarPedidoAsync(
            id,
            currentUser.UsuarioId,
            currentUser.EsAdminPlataforma,
            input?.Motivo,
            cancellationToken);

        if (!result.Exito || result.Data is null)
            return StatusCode(result.StatusCode, new { mensaje = result.MensajeError });

        return Ok(result.Data);
    }

    [HttpPatch("{id:long}/estado")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<PedidoResponseDto>> UpdateEstado(
        long id,
        [FromBody] ActualizarEstadoPedidoDto input,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;

        var estadoNuevo = await _context.EstadosPedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EstadoId == input.EstadoNuevoId, cancellationToken);

        if (estadoNuevo is null)
            return NotFound(new { mensaje = $"Estado de pedido con ID {input.EstadoNuevoId} no encontrado." });

        if (estadoNuevo.Ambito != "GLOBAL" && estadoNuevo.Ambito != "AMBOS")
            return BadRequest(new { mensaje = $"El estado '{estadoNuevo.Codigo}' no aplica al ámbito GLOBAL." });

        var usuarioCambioId = input.UsuarioCambioId ?? currentUser.UsuarioId;
        if (input.UsuarioCambioId.HasValue)
        {
            var usuarioExiste = await _context.Usuarios
                .AnyAsync(u => u.UsuarioId == input.UsuarioCambioId.Value, cancellationToken);

            if (!usuarioExiste)
                return NotFound(new { mensaje = $"Usuario con ID {input.UsuarioCambioId.Value} no encontrado." });
        }

        // Si el cambio es a CANCELADO/ANULADO, ejecuta liberación automática de stock reservado
        if (OrderWorkflowService.EsEstadoCancelado(estadoNuevo.Codigo))
        {
            var cancelResult = await _workflowService.CancelarPedidoAsync(
                id,
                usuarioCambioId,
                esAdminPlataforma: true,
                input.Comentario,
                cancellationToken);

            if (!cancelResult.Exito || cancelResult.Data is null)
                return StatusCode(cancelResult.StatusCode, new { mensaje = cancelResult.MensajeError });

            return Ok(cancelResult.Data);
        }

        var pedido = await _context.Pedidos
            .FirstOrDefaultAsync(p => p.PedidoId == id, cancellationToken);

        if (pedido is null)
            return NotFound(new { mensaje = $"Pedido con ID {id} no encontrado." });

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var estadoAnteriorId = pedido.EstadoId;
        pedido.EstadoId = input.EstadoNuevoId;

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

        var actualizado = await ConsultaPedidoCompleta()
            .FirstAsync(p => p.PedidoId == id, cancellationToken);

        return Ok(PedidosPromocionesHelper.ToPedidoDto(actualizado));
    }

    private IQueryable<Pedido> ConsultaPedidoResumen() =>
        _context.Pedidos
            .AsNoTracking()
            .Include(p => p.Estado)
            .Include(p => p.Promocion)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Estado)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Tienda)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Detalles)
            .AsSplitQuery();

    private IQueryable<Pedido> ConsultaPedidoCompleta() =>
        _context.Pedidos
            .AsNoTracking()
            .Include(p => p.Estado)
            .Include(p => p.Promocion)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Estado)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Tienda)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.PromocionTienda)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Detalles)
            .Include(p => p.HistorialPedidos)
                .ThenInclude(h => h.EstadoAnterior)
            .Include(p => p.HistorialPedidos)
                .ThenInclude(h => h.EstadoNuevo)
            .AsSplitQuery();
}
