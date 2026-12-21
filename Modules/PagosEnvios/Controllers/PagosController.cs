using System.Text.Json;
using Backend.Data;
using Backend.Modules.PagosEnvios.DTOs;
using Backend.Modules.PagosEnvios.Entities;
using Backend.Modules.PedidosPromociones.Services;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PagosEnvios.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize]
public class PagosController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly OrderWorkflowService _workflowService;

    public PagosController(AppDbContext context, OrderWorkflowService workflowService)
    {
        _context = context;
        _workflowService = workflowService;
    }

    [HttpGet]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<IEnumerable<PagoResponseDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var pagos = await _context.Pagos
            .AsNoTracking()
            .Select(p => new PagoResponseDto(
                p.PagoId,
                p.PedidoId,
                p.MetodoPagoId,
                p.TransaccionExternaId,
                p.Monto,
                p.Moneda,
                p.EstadoPago,
                p.RespuestaPasarela,
                p.FechaPago))
            .ToListAsync(cancellationToken);

        return Ok(pagos);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PagoResponseDto>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var pago = await _context.Pagos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.PagoId == id, cancellationToken);

        if (pago is null)
            return NotFound(new { mensaje = "Pago no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma)
        {
            var pedidoUsuarioId = await _context.Pedidos
                .AsNoTracking()
                .Where(p => p.PedidoId == pago.PedidoId)
                .Select(p => (long?)p.UsuarioId)
                .FirstOrDefaultAsync(cancellationToken);

            if (pedidoUsuarioId != currentUser.UsuarioId)
                return AuthHelper.ForbiddenResult("No tienes permiso para consultar este pago.");
        }

        return Ok(ToResponse(pago));
    }

    [HttpGet("pedido/{pedidoId:long}")]
    public async Task<ActionResult<IEnumerable<PagoResponseDto>>> GetByPedido(
        long pedidoId,
        CancellationToken cancellationToken)
    {
        var pedidoInfo = await _context.Pedidos
            .AsNoTracking()
            .Where(p => p.PedidoId == pedidoId)
            .Select(p => new { p.PedidoId, p.UsuarioId })
            .FirstOrDefaultAsync(cancellationToken);

        if (pedidoInfo is null)
            return NotFound(new { mensaje = "Pedido no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma && pedidoInfo.UsuarioId != currentUser.UsuarioId)
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los pagos de este pedido.");

        var pagos = await _context.Pagos
            .AsNoTracking()
            .Where(p => p.PedidoId == pedidoId)
            .Select(p => new PagoResponseDto(
                p.PagoId,
                p.PedidoId,
                p.MetodoPagoId,
                p.TransaccionExternaId,
                p.Monto,
                p.Moneda,
                p.EstadoPago,
                p.RespuestaPasarela,
                p.FechaPago))
            .ToListAsync(cancellationToken);

        return Ok(pagos);
    }

    [HttpPost]
    public async Task<ActionResult<PagoResponseDto>> Create(
        [FromBody] PagoCreateDto input,
        CancellationToken cancellationToken)
    {
        var pedidoInfo = await _context.Pedidos
            .AsNoTracking()
            .Where(p => p.PedidoId == input.PedidoId)
            .Select(p => new
            {
                p.PedidoId,
                p.UsuarioId,
                p.TotalGeneral,
                p.Moneda,
                EstadoCodigo = p.Estado.Codigo
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (pedidoInfo is null)
            return NotFound(new { mensaje = "El pedido indicado no existe." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma && pedidoInfo.UsuarioId != currentUser.UsuarioId)
            return AuthHelper.ForbiddenResult("No tienes permiso para registrar pagos en un pedido de otro usuario.");

        if (OrderWorkflowService.EsEstadoCancelado(pedidoInfo.EstadoCodigo))
            return Conflict(new { mensaje = "No se pueden registrar pagos para un pedido cancelado." });

        var yaCapturado = await _context.Pagos
            .AsNoTracking()
            .AnyAsync(p => p.PedidoId == input.PedidoId && p.EstadoPago == "CAPTURADO", cancellationToken);

        if (yaCapturado)
            return Conflict(new { mensaje = "El pedido ya cuenta con un pago capturado." });

        var monedaInput = input.Moneda.Trim().ToUpperInvariant();
        if (monedaInput.Length != 3)
            return BadRequest(new { mensaje = "La moneda debe tener exactamente 3 caracteres." });

        var monedaPedido = pedidoInfo.Moneda.Trim().ToUpperInvariant();
        if (!string.Equals(monedaInput, monedaPedido, StringComparison.Ordinal))
        {
            return BadRequest(new
            {
                mensaje = $"La moneda del pago ('{monedaInput}') no coincide con la moneda del pedido ('{monedaPedido}')."
            });
        }

        var montoRedondeado = Math.Round(input.Monto, 2, MidpointRounding.AwayFromZero);
        var totalPedidoRedondeado = Math.Round(pedidoInfo.TotalGeneral, 2, MidpointRounding.AwayFromZero);
        if (montoRedondeado != totalPedidoRedondeado)
        {
            return BadRequest(new
            {
                mensaje = $"El monto del pago ({montoRedondeado:0.00}) debe coincidir con el total general del pedido ({totalPedidoRedondeado:0.00})."
            });
        }

        var metodo = await _context.MetodosPago
            .AsNoTracking()
            .FirstOrDefaultAsync(
                m => m.MetodoPagoId == input.MetodoPagoId,
                cancellationToken);

        if (metodo is null || !metodo.Activo)
            return BadRequest(new { mensaje = "El método de pago no existe o está inactivo." });

        if (!string.IsNullOrWhiteSpace(input.TransaccionExternaId))
        {
            var transaccionExiste = await _context.Pagos
                .AnyAsync(
                    p => p.TransaccionExternaId == input.TransaccionExternaId,
                    cancellationToken);

            if (transaccionExiste)
                return Conflict(new { mensaje = "La transacción externa ya está registrada." });
        }

        var pago = new Pago
        {
            PedidoId = input.PedidoId,
            MetodoPagoId = input.MetodoPagoId,
            TransaccionExternaId = string.IsNullOrWhiteSpace(input.TransaccionExternaId)
                ? null
                : input.TransaccionExternaId.Trim(),
            Monto = montoRedondeado,
            Moneda = monedaInput,
            EstadoPago = "PENDIENTE",
            FechaPago = DateTime.UtcNow
        };

        _context.Pagos.Add(pago);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = pago.PagoId },
            ToResponse(pago));
    }

    [HttpPut("{id:long}/estado")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<PagoResponseDto>> UpdateEstado(
        long id,
        [FromBody] PagoUpdateDto input,
        CancellationToken cancellationToken)
    {
        var estadosPermitidos = new[]
        {
            "PENDIENTE",
            "AUTORIZADO",
            "CAPTURADO",
            "FALLIDO",
            "REEMBOLSADO"
        };

        var nuevoEstado = input.EstadoPago.Trim().ToUpperInvariant();

        if (!estadosPermitidos.Contains(nuevoEstado))
            return BadRequest(new { mensaje = "El estado de pago no es válido." });

        var respuestaPasarela = string.IsNullOrWhiteSpace(input.RespuestaPasarela)
            ? null
            : input.RespuestaPasarela.Trim();

        if (respuestaPasarela is not null)
        {
            try
            {
                using var _ = JsonDocument.Parse(respuestaPasarela);
            }
            catch (JsonException)
            {
                return BadRequest(new { mensaje = "El campo RespuestaPasarela debe contener un JSON válido." });
            }
        }

        var currentUser = HttpContext.GetAuthUser()!;
        var result = await _workflowService.ActualizarEstadoPagoYSincronizarAsync(
            id,
            nuevoEstado,
            respuestaPasarela,
            currentUser.UsuarioId,
            cancellationToken);

        if (!result.Exito || result.Data is null)
            return StatusCode(result.StatusCode, new { mensaje = result.MensajeError });

        return Ok(ToResponse(result.Data));
    }

    private static PagoResponseDto ToResponse(Pago p) => new(
        p.PagoId,
        p.PedidoId,
        p.MetodoPagoId,
        p.TransaccionExternaId,
        p.Monto,
        p.Moneda,
        p.EstadoPago,
        p.RespuestaPasarela,
        p.FechaPago);
}
