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
public class EstadosPedidosController : ControllerBase
{
    private static readonly HashSet<string> AmbitosPermitidos = ["GLOBAL", "SUBPEDIDO", "AMBOS"];
    private readonly AppDbContext _context;

    public EstadosPedidosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EstadoPedidoResponseDto>>> GetAll(
        [FromQuery] string? ambito,
        CancellationToken cancellationToken)
    {
        var query = _context.EstadosPedidos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(ambito))
        {
            var ambitoNormalizado = ambito.Trim().ToUpperInvariant();
            if (!AmbitosPermitidos.Contains(ambitoNormalizado))
            {
                return BadRequest(new
                {
                    mensaje = "Ámbito inválido. Valores permitidos: GLOBAL, SUBPEDIDO, AMBOS."
                });
            }

            query = query.Where(e => e.Ambito == ambitoNormalizado || e.Ambito == "AMBOS");
        }

        var estados = await query
            .OrderBy(e => e.OrdenSecuencia)
            .ThenBy(e => e.EstadoId)
            .ToListAsync(cancellationToken);

        return Ok(estados.Select(PedidosPromocionesHelper.ToEstadoDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EstadoPedidoResponseDto>> GetById(short id, CancellationToken cancellationToken)
    {
        var estado = await _context.EstadosPedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EstadoId == id, cancellationToken);

        if (estado is null)
            return NotFound(new { mensaje = $"Estado de pedido con ID {id} no encontrado." });

        return Ok(PedidosPromocionesHelper.ToEstadoDto(estado));
    }

    [HttpPost]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<EstadoPedidoResponseDto>> Create(
        [FromBody] EstadoPedidoRequestDto input,
        CancellationToken cancellationToken)
    {
        var codigo = input.Codigo.Trim().ToUpperInvariant();
        var ambito = input.Ambito.Trim().ToUpperInvariant();

        if (!AmbitosPermitidos.Contains(ambito))
        {
            return BadRequest(new
            {
                mensaje = "Ámbito inválido. Valores permitidos: GLOBAL, SUBPEDIDO, AMBOS."
            });
        }

        var codigoExiste = await _context.EstadosPedidos
            .AnyAsync(e => e.Codigo == codigo, cancellationToken);

        if (codigoExiste)
            return Conflict(new { mensaje = $"Ya existe un estado de pedido con el código '{codigo}'." });

        var estado = new EstadoPedido
        {
            Codigo = codigo,
            Nombre = input.Nombre.Trim(),
            Ambito = ambito,
            OrdenSecuencia = input.OrdenSecuencia
        };

        _context.EstadosPedidos.Add(estado);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = estado.EstadoId }, PedidosPromocionesHelper.ToEstadoDto(estado));
    }

    [HttpPut("{id:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<EstadoPedidoResponseDto>> Update(
        short id,
        [FromBody] EstadoPedidoRequestDto input,
        CancellationToken cancellationToken)
    {
        var estado = await _context.EstadosPedidos
            .FirstOrDefaultAsync(e => e.EstadoId == id, cancellationToken);

        if (estado is null)
            return NotFound(new { mensaje = $"Estado de pedido con ID {id} no encontrado." });

        var codigo = input.Codigo.Trim().ToUpperInvariant();
        var ambito = input.Ambito.Trim().ToUpperInvariant();

        if (!AmbitosPermitidos.Contains(ambito))
        {
            return BadRequest(new
            {
                mensaje = "Ámbito inválido. Valores permitidos: GLOBAL, SUBPEDIDO, AMBOS."
            });
        }

        var codigoDuplicado = await _context.EstadosPedidos
            .AnyAsync(e => e.Codigo == codigo && e.EstadoId != id, cancellationToken);

        if (codigoDuplicado)
            return Conflict(new { mensaje = $"El código '{codigo}' ya está en uso por otro estado." });

        estado.Codigo = codigo;
        estado.Nombre = input.Nombre.Trim();
        estado.Ambito = ambito;
        estado.OrdenSecuencia = input.OrdenSecuencia;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(PedidosPromocionesHelper.ToEstadoDto(estado));
    }

    [HttpDelete("{id:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<IActionResult> Delete(short id, CancellationToken cancellationToken)
    {
        var estado = await _context.EstadosPedidos
            .FirstOrDefaultAsync(e => e.EstadoId == id, cancellationToken);

        if (estado is null)
            return NotFound(new { mensaje = $"Estado de pedido con ID {id} no encontrado." });

        var enUso = await _context.Pedidos.AnyAsync(p => p.EstadoId == id, cancellationToken)
            || await _context.PedidosEmpresas.AnyAsync(pe => pe.EstadoId == id, cancellationToken)
            || await _context.HistorialPedidos.AnyAsync(h => h.EstadoAnteriorId == id || h.EstadoNuevoId == id, cancellationToken);

        if (enUso)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el estado {id} porque está referenciado en pedidos o historial."
            });
        }

        _context.EstadosPedidos.Remove(estado);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el estado {id} por restricción de llave foránea."
            });
        }

        return NoContent();
    }
}
