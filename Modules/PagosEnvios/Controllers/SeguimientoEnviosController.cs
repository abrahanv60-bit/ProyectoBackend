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
public class SeguimientoEnviosController : ControllerBase
{
    private static readonly HashSet<string> EstadosEnvioSincronizables =
    [
        "PENDIENTE",
        "ETIQUETA_CREADA",
        "EN_TRANSITO",
        "ENTREGADO",
        "DEVUELTO"
    ];

    private readonly AppDbContext _context;
    private readonly OrderWorkflowService _workflowService;

    public SeguimientoEnviosController(AppDbContext context, OrderWorkflowService workflowService)
    {
        _context = context;
        _workflowService = workflowService;
    }

    [HttpGet]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<IEnumerable<SeguimientoEnvioResponseDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var seguimientos = await _context.SeguimientosEnvios
            .AsNoTracking()
            .OrderByDescending(s => s.FechaEvento)
            .Select(s => ToResponse(s))
            .ToListAsync(cancellationToken);

        return Ok(seguimientos);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<SeguimientoEnvioResponseDto>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var seguimiento = await _context.SeguimientosEnvios
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.SeguimientoId == id,
                cancellationToken);

        if (seguimiento is null)
            return NotFound(new { mensaje = "Registro de seguimiento no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!await TieneAccesoLecturaEnvioAsync(seguimiento.EnvioId, currentUser, cancellationToken))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar este registro de seguimiento.");

        return Ok(ToResponse(seguimiento));
    }

    [HttpGet("envio/{envioId:long}")]
    public async Task<ActionResult<IEnumerable<SeguimientoEnvioResponseDto>>> GetByEnvio(
        long envioId,
        CancellationToken cancellationToken)
    {
        var existeEnvio = await _context.Envios
            .AnyAsync(e => e.EnvioId == envioId, cancellationToken);

        if (!existeEnvio)
            return NotFound(new { mensaje = "El envío no existe." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!await TieneAccesoLecturaEnvioAsync(envioId, currentUser, cancellationToken))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar el seguimiento de este envío.");

        var seguimientos = await _context.SeguimientosEnvios
            .AsNoTracking()
            .Where(s => s.EnvioId == envioId)
            .OrderByDescending(s => s.FechaEvento)
            .Select(s => ToResponse(s))
            .ToListAsync(cancellationToken);

        return Ok(seguimientos);
    }

    [HttpPost]
    public async Task<ActionResult<SeguimientoEnvioResponseDto>> Create(
        [FromBody] SeguimientoEnvioCreateDto input,
        CancellationToken cancellationToken)
    {
        var envio = await _context.Envios
            .FirstOrDefaultAsync(e => e.EnvioId == input.EnvioId, cancellationToken);

        if (envio is null)
            return NotFound(new { mensaje = "El envío indicado no existe." });

        var envioTiendaId = await _context.PedidosEmpresas
            .AsNoTracking()
            .Where(pe => pe.PedidoEmpresaId == envio.PedidoEmpresaId)
            .Select(pe => (long?)pe.TiendaId)
            .FirstOrDefaultAsync(cancellationToken);

        var currentUser = HttpContext.GetAuthUser()!;
        if (!envioTiendaId.HasValue || !currentUser.PuedeGestionarTienda(envioTiendaId.Value))
            return AuthHelper.ForbiddenResult("Solo la tienda vendedora o un administrador de plataforma pueden registrar eventos de seguimiento.");

        var estadoEvento = input.Estado.Trim().ToUpperInvariant();

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var seguimiento = new SeguimientoEnvio
        {
            EnvioId = input.EnvioId,
            Estado = estadoEvento,
            Ubicacion = input.Ubicacion?.Trim(),
            Descripcion = input.Descripcion.Trim(),
            FechaEvento = DateTime.UtcNow
        };

        _context.SeguimientosEnvios.Add(seguimiento);

        if (EstadosEnvioSincronizables.Contains(estadoEvento)
            && !string.Equals(envio.EstadoEnvio, estadoEvento, StringComparison.OrdinalIgnoreCase))
        {
            var estadoAnterior = envio.EstadoEnvio;
            envio.EstadoEnvio = estadoEvento;

            var syncRes = await _workflowService.SincronizarTransicionEnvioEnTransaccionAsync(
                envio,
                estadoAnterior,
                estadoEvento,
                currentUser.UsuarioId,
                registrarSeguimientoAutomatico: false,
                cancellationToken);

            if (!syncRes.Exito)
            {
                await transaction.RollbackAsync(cancellationToken);
                return StatusCode(syncRes.StatusCode, new { mensaje = syncRes.MensajeError });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = seguimiento.SeguimientoId },
            ToResponse(seguimiento));
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<SeguimientoEnvioResponseDto>> Update(
        long id,
        [FromBody] SeguimientoEnvioUpdateDto input,
        CancellationToken cancellationToken)
    {
        var seguimiento = await _context.SeguimientosEnvios
            .FirstOrDefaultAsync(
                s => s.SeguimientoId == id,
                cancellationToken);

        if (seguimiento is null)
            return NotFound(new { mensaje = "Registro de seguimiento no encontrado." });

        var envioTiendaId = await ObtenerTiendaDeEnvioAsync(seguimiento.EnvioId, cancellationToken);
        var currentUser = HttpContext.GetAuthUser()!;
        if (!envioTiendaId.HasValue || !currentUser.PuedeGestionarTienda(envioTiendaId.Value))
            return AuthHelper.ForbiddenResult("Solo la tienda vendedora o un administrador de plataforma pueden modificar eventos de seguimiento.");

        seguimiento.Estado = input.Estado.Trim().ToUpperInvariant();
        seguimiento.Ubicacion = input.Ubicacion?.Trim();
        seguimiento.Descripcion = input.Descripcion.Trim();

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(seguimiento));
    }

    private async Task<long?> ObtenerTiendaDeEnvioAsync(long envioId, CancellationToken cancellationToken)
    {
        var pedidoEmpresaId = await _context.Envios
            .AsNoTracking()
            .Where(e => e.EnvioId == envioId)
            .Select(e => (long?)e.PedidoEmpresaId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!pedidoEmpresaId.HasValue)
            return null;

        return await _context.PedidosEmpresas
            .AsNoTracking()
            .Where(pe => pe.PedidoEmpresaId == pedidoEmpresaId.Value)
            .Select(pe => (long?)pe.TiendaId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<bool> TieneAccesoLecturaEnvioAsync(
        long envioId,
        AuthUser currentUser,
        CancellationToken cancellationToken)
    {
        if (currentUser.EsAdminPlataforma)
            return true;

        var pedidoEmpresaId = await _context.Envios
            .AsNoTracking()
            .Where(e => e.EnvioId == envioId)
            .Select(e => (long?)e.PedidoEmpresaId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!pedidoEmpresaId.HasValue)
            return false;

        var info = await _context.PedidosEmpresas
            .AsNoTracking()
            .Where(pe => pe.PedidoEmpresaId == pedidoEmpresaId.Value)
            .Select(pe => new { pe.TiendaId, PedidoUsuarioId = pe.Pedido.UsuarioId })
            .FirstOrDefaultAsync(cancellationToken);

        if (info is null)
            return false;

        return info.PedidoUsuarioId == currentUser.UsuarioId
            || currentUser.TiendasIds.Contains(info.TiendaId);
    }

    private static SeguimientoEnvioResponseDto ToResponse(SeguimientoEnvio s) => new(
        s.SeguimientoId,
        s.EnvioId,
        s.Estado,
        s.Ubicacion,
        s.Descripcion,
        s.FechaEvento);
}
