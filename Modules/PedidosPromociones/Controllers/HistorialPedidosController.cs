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
public class HistorialPedidosController : ControllerBase
{
    private readonly AppDbContext _context;

    public HistorialPedidosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("pedido/{pedidoId:long}")]
    public async Task<ActionResult<IEnumerable<HistorialPedidoResponseDto>>> GetByPedido(
        long pedidoId,
        CancellationToken cancellationToken)
    {
        var pedidoInfo = await _context.Pedidos
            .AsNoTracking()
            .Where(p => p.PedidoId == pedidoId)
            .Select(p => new
            {
                p.UsuarioId,
                TiendasIds = p.PedidosEmpresas.Select(pe => pe.TiendaId).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (pedidoInfo is null)
            return NotFound(new { mensaje = $"Pedido con ID {pedidoId} no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;
        var tieneAcceso = currentUser.EsAdminPlataforma
            || pedidoInfo.UsuarioId == currentUser.UsuarioId
            || pedidoInfo.TiendasIds.Any(tid => currentUser.TiendasIds.Contains(tid));

        if (!tieneAcceso)
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar el historial de este pedido.");

        var historial = await _context.HistorialPedidos
            .AsNoTracking()
            .Include(h => h.EstadoAnterior)
            .Include(h => h.EstadoNuevo)
            .Where(h => h.PedidoId == pedidoId)
            .OrderBy(h => h.FechaCambio)
            .ThenBy(h => h.HistorialId)
            .ToListAsync(cancellationToken);

        return Ok(historial.Select(PedidosPromocionesHelper.ToHistorialDto));
    }

    [HttpGet("subpedido/{pedidoEmpresaId:long}")]
    public async Task<ActionResult<IEnumerable<HistorialPedidoResponseDto>>> GetBySubpedido(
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
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar el historial de este sub-pedido.");
        }

        var historial = await _context.HistorialPedidos
            .AsNoTracking()
            .Include(h => h.EstadoAnterior)
            .Include(h => h.EstadoNuevo)
            .Where(h => h.PedidoEmpresaId == pedidoEmpresaId)
            .OrderBy(h => h.FechaCambio)
            .ThenBy(h => h.HistorialId)
            .ToListAsync(cancellationToken);

        return Ok(historial.Select(PedidosPromocionesHelper.ToHistorialDto));
    }

    [HttpPost]
    public async Task<ActionResult<HistorialPedidoResponseDto>> Create(
        [FromBody] RegistrarHistorialDto input,
        CancellationToken cancellationToken)
    {
        var pedidoExiste = await _context.Pedidos
            .AnyAsync(p => p.PedidoId == input.PedidoId, cancellationToken);

        if (!pedidoExiste)
            return NotFound(new { mensaje = $"Pedido con ID {input.PedidoId} no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;

        if (!currentUser.EsAdminPlataforma)
        {
            if (!input.PedidoEmpresaId.HasValue)
                return AuthHelper.ForbiddenResult("Solo un administrador de plataforma puede registrar historial global del pedido.");

            var subpedidoTiendaId = await _context.PedidosEmpresas
                .AsNoTracking()
                .Where(pe => pe.PedidoEmpresaId == input.PedidoEmpresaId.Value && pe.PedidoId == input.PedidoId)
                .Select(pe => (long?)pe.TiendaId)
                .FirstOrDefaultAsync(cancellationToken);

            if (!subpedidoTiendaId.HasValue)
            {
                return BadRequest(new
                {
                    mensaje = $"El sub-pedido {input.PedidoEmpresaId.Value} no existe o no pertenece al pedido {input.PedidoId}."
                });
            }

            if (!currentUser.PuedeGestionarTienda(subpedidoTiendaId.Value))
                return AuthHelper.ForbiddenResult("No tienes permiso para registrar historial en este sub-pedido.");
        }
        else if (input.PedidoEmpresaId.HasValue)
        {
            var subpedidoValido = await _context.PedidosEmpresas
                .AnyAsync(pe => pe.PedidoEmpresaId == input.PedidoEmpresaId.Value
                    && pe.PedidoId == input.PedidoId, cancellationToken);

            if (!subpedidoValido)
            {
                return BadRequest(new
                {
                    mensaje = $"El sub-pedido {input.PedidoEmpresaId.Value} no existe o no pertenece al pedido {input.PedidoId}."
                });
            }
        }

        if (input.UsuarioCambioId.HasValue && input.UsuarioCambioId.Value != currentUser.UsuarioId && !currentUser.EsAdminPlataforma)
            return AuthHelper.ForbiddenResult("No puedes registrar historial a nombre de otro usuario.");

        if (input.EstadoAnteriorId.HasValue)
        {
            var anteriorExiste = await _context.EstadosPedidos
                .AnyAsync(e => e.EstadoId == input.EstadoAnteriorId.Value, cancellationToken);

            if (!anteriorExiste)
                return NotFound(new { mensaje = $"Estado anterior con ID {input.EstadoAnteriorId.Value} no encontrado." });
        }

        var nuevoExiste = await _context.EstadosPedidos
            .AnyAsync(e => e.EstadoId == input.EstadoNuevoId, cancellationToken);

        if (!nuevoExiste)
            return NotFound(new { mensaje = $"Estado nuevo con ID {input.EstadoNuevoId} no encontrado." });

        if (input.UsuarioCambioId.HasValue)
        {
            var usuarioExiste = await _context.Usuarios
                .AnyAsync(u => u.UsuarioId == input.UsuarioCambioId.Value, cancellationToken);

            if (!usuarioExiste)
                return NotFound(new { mensaje = $"Usuario con ID {input.UsuarioCambioId.Value} no encontrado." });
        }

        var usuarioCambioId = input.UsuarioCambioId ?? currentUser.UsuarioId;

        var historial = new HistorialPedido
        {
            PedidoId = input.PedidoId,
            PedidoEmpresaId = input.PedidoEmpresaId,
            EstadoAnteriorId = input.EstadoAnteriorId,
            EstadoNuevoId = input.EstadoNuevoId,
            UsuarioCambioId = usuarioCambioId,
            Comentario = input.Comentario?.Trim(),
            FechaCambio = DateTime.UtcNow
        };

        _context.HistorialPedidos.Add(historial);
        await _context.SaveChangesAsync(cancellationToken);

        var creado = await _context.HistorialPedidos
            .AsNoTracking()
            .Include(h => h.EstadoAnterior)
            .Include(h => h.EstadoNuevo)
            .FirstAsync(h => h.HistorialId == historial.HistorialId, cancellationToken);

        return CreatedAtAction(
            nameof(GetByPedido),
            new { pedidoId = historial.PedidoId },
            PedidosPromocionesHelper.ToHistorialDto(creado));
    }
}
