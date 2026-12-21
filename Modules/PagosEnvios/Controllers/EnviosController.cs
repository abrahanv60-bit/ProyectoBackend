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
public class EnviosController : ControllerBase
{
    private static readonly string[] EstadosEnvioPermitidos =
    [
        "PENDIENTE",
        "ETIQUETA_CREADA",
        "EN_TRANSITO",
        "ENTREGADO",
        "DEVUELTO"
    ];

    private readonly AppDbContext _context;
    private readonly OrderWorkflowService _workflowService;

    public EnviosController(AppDbContext context, OrderWorkflowService workflowService)
    {
        _context = context;
        _workflowService = workflowService;
    }

    [HttpGet]
    [AppAuthorize(RequiereVendedorOAdmin = true)]
    public async Task<ActionResult<IEnumerable<EnvioResponseDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var query = _context.Envios.AsNoTracking();

        if (!currentUser.EsAdminPlataforma)
        {
            var pedidosEmpresaPermitidos = _context.PedidosEmpresas
                .AsNoTracking()
                .Where(pe => currentUser.TiendasIds.Contains(pe.TiendaId))
                .Select(pe => pe.PedidoEmpresaId);

            query = query.Where(e => pedidosEmpresaPermitidos.Contains(e.PedidoEmpresaId));
        }

        var envios = await query
            .Select(e => ToResponse(e))
            .ToListAsync(cancellationToken);

        return Ok(envios);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<EnvioResponseDto>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var envio = await _context.Envios
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EnvioId == id, cancellationToken);

        if (envio is null)
            return NotFound(new { mensaje = "Envío no encontrado." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!await TieneAccesoLecturaSubpedidoAsync(envio.PedidoEmpresaId, currentUser, cancellationToken))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar este envío.");

        return Ok(ToResponse(envio));
    }

    [HttpGet("pedido-empresa/{pedidoEmpresaId:long}")]
    public async Task<ActionResult<IEnumerable<EnvioResponseDto>>> GetByPedidoEmpresa(
        long pedidoEmpresaId,
        CancellationToken cancellationToken)
    {
        var subpedidoInfo = await _context.PedidosEmpresas
            .AsNoTracking()
            .Where(pe => pe.PedidoEmpresaId == pedidoEmpresaId)
            .Select(pe => new { pe.TiendaId, PedidoUsuarioId = pe.Pedido.UsuarioId })
            .FirstOrDefaultAsync(cancellationToken);

        if (subpedidoInfo is null)
            return NotFound(new { mensaje = "El pedido de empresa no existe." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.EsAdminPlataforma
            && subpedidoInfo.PedidoUsuarioId != currentUser.UsuarioId
            && !currentUser.TiendasIds.Contains(subpedidoInfo.TiendaId))
        {
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los envíos de este sub-pedido.");
        }

        var envios = await _context.Envios
            .AsNoTracking()
            .Where(e => e.PedidoEmpresaId == pedidoEmpresaId)
            .Select(e => ToResponse(e))
            .ToListAsync(cancellationToken);

        return Ok(envios);
    }

    [HttpPost]
    public async Task<ActionResult<EnvioResponseDto>> Create(
        [FromBody] EnvioCreateDto input,
        CancellationToken cancellationToken)
    {
        var subpedidoInfo = await _context.PedidosEmpresas
            .AsNoTracking()
            .Where(pe => pe.PedidoEmpresaId == input.PedidoEmpresaId)
            .Select(pe => new
            {
                pe.TiendaId,
                EmpresaId = pe.Tienda.EmpresaId,
                EstadoCodigo = pe.Estado.Codigo,
                AlmacenesDetalles = pe.Detalles
                    .Where(d => d.AlmacenId.HasValue)
                    .Select(d => d.AlmacenId!.Value)
                    .Distinct()
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (subpedidoInfo is null)
            return NotFound(new { mensaje = "El pedido de empresa no existe." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarTienda(subpedidoInfo.TiendaId))
            return AuthHelper.ForbiddenResult("Solo la tienda vendedora o un administrador de plataforma pueden registrar envíos para este sub-pedido.");

        if (OrderWorkflowService.EsEstadoCancelado(subpedidoInfo.EstadoCodigo))
            return Conflict(new { mensaje = "No se puede registrar un envío para un sub-pedido cancelado." });

        var almacenOrigenId = input.AlmacenOrigenId;
        if (almacenOrigenId.HasValue)
        {
            var almacen = await _context.Almacenes
                .AsNoTracking()
                .Where(a => a.AlmacenId == almacenOrigenId.Value)
                .Select(a => new { a.AlmacenId, a.EmpresaId })
                .FirstOrDefaultAsync(cancellationToken);

            if (almacen is null)
                return NotFound(new { mensaje = "El almacén de origen no existe." });

            if (almacen.EmpresaId != subpedidoInfo.EmpresaId)
            {
                return BadRequest(new
                {
                    mensaje = "El almacén de origen no pertenece a la empresa del sub-pedido."
                });
            }
        }
        else if (subpedidoInfo.AlmacenesDetalles.Count == 1)
        {
            almacenOrigenId = subpedidoInfo.AlmacenesDetalles[0];
        }

        var envio = new Envio
        {
            PedidoEmpresaId = input.PedidoEmpresaId,
            AlmacenOrigenId = almacenOrigenId,
            Transportadora = input.Transportadora.Trim(),
            NumeroGuia = input.NumeroGuia?.Trim(),
            UrlRastreo = input.UrlRastreo?.Trim(),
            CostoEnvio = input.CostoEnvio,
            EstadoEnvio = "PENDIENTE",
            FechaEstimadaEntrega = input.FechaEstimadaEntrega
        };

        _context.Envios.Add(envio);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = envio.EnvioId },
            ToResponse(envio));
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<EnvioResponseDto>> Update(
        long id,
        [FromBody] EnvioUpdateDto input,
        CancellationToken cancellationToken)
    {
        var envio = await _context.Envios
            .FirstOrDefaultAsync(e => e.EnvioId == id, cancellationToken);

        if (envio is null)
            return NotFound(new { mensaje = "Envío no encontrado." });

        var subpedidoTiendaId = await _context.PedidosEmpresas
            .AsNoTracking()
            .Where(pe => pe.PedidoEmpresaId == envio.PedidoEmpresaId)
            .Select(pe => (long?)pe.TiendaId)
            .FirstOrDefaultAsync(cancellationToken);

        var currentUser = HttpContext.GetAuthUser()!;
        if (!subpedidoTiendaId.HasValue || !currentUser.PuedeGestionarTienda(subpedidoTiendaId.Value))
            return AuthHelper.ForbiddenResult("Solo la tienda vendedora o un administrador de plataforma pueden modificar este envío.");

        var nuevoEstado = input.EstadoEnvio.Trim().ToUpperInvariant();

        if (!EstadosEnvioPermitidos.Contains(nuevoEstado))
            return BadRequest(new { mensaje = "El estado del envío no es válido." });

        if (input.FechaEntregaReal.HasValue &&
            nuevoEstado != "ENTREGADO")
        {
            return BadRequest(new
            {
                mensaje = "La fecha de entrega real solo corresponde al estado ENTREGADO."
            });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var estadoAnterior = envio.EstadoEnvio;
        envio.Transportadora = input.Transportadora.Trim();
        envio.NumeroGuia = input.NumeroGuia?.Trim();
        envio.UrlRastreo = input.UrlRastreo?.Trim();
        envio.CostoEnvio = input.CostoEnvio;
        envio.EstadoEnvio = nuevoEstado;
        envio.FechaDespacho = input.FechaDespacho ?? envio.FechaDespacho;
        envio.FechaEstimadaEntrega = input.FechaEstimadaEntrega;
        envio.FechaEntregaReal = input.FechaEntregaReal ?? envio.FechaEntregaReal;

        var syncRes = await _workflowService.SincronizarTransicionEnvioEnTransaccionAsync(
            envio,
            estadoAnterior,
            nuevoEstado,
            currentUser.UsuarioId,
            registrarSeguimientoAutomatico: true,
            cancellationToken);

        if (!syncRes.Exito)
        {
            await transaction.RollbackAsync(cancellationToken);
            return StatusCode(syncRes.StatusCode, new { mensaje = syncRes.MensajeError });
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Ok(ToResponse(envio));
    }

    private async Task<bool> TieneAccesoLecturaSubpedidoAsync(
        long pedidoEmpresaId,
        AuthUser currentUser,
        CancellationToken cancellationToken)
    {
        if (currentUser.EsAdminPlataforma)
            return true;

        var info = await _context.PedidosEmpresas
            .AsNoTracking()
            .Where(pe => pe.PedidoEmpresaId == pedidoEmpresaId)
            .Select(pe => new { pe.TiendaId, PedidoUsuarioId = pe.Pedido.UsuarioId })
            .FirstOrDefaultAsync(cancellationToken);

        if (info is null)
            return false;

        return info.PedidoUsuarioId == currentUser.UsuarioId
            || currentUser.TiendasIds.Contains(info.TiendaId);
    }

    private static EnvioResponseDto ToResponse(Envio e) => new(
        e.EnvioId,
        e.PedidoEmpresaId,
        e.AlmacenOrigenId,
        e.Transportadora,
        e.NumeroGuia,
        e.UrlRastreo,
        e.CostoEnvio,
        e.EstadoEnvio,
        e.FechaDespacho,
        e.FechaEstimadaEntrega,
        e.FechaEntregaReal);
}
