using Backend.Data;
using Backend.Modules.InventarioCompra.DTOs;
using Backend.Modules.InventarioCompra.Entities;
using Backend.Modules.PedidosPromociones.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.InventarioCompra.Controllers;

[ApiController]
[Route("api/listas-deseos")]
[PedidosAuthorize]
public class ListasDeseosController : ControllerBase
{
    private readonly AppDbContext _context;

    public ListasDeseosController(AppDbContext context) => _context = context;

    // El usuario siempre sale del token, nunca de la URL ni del cuerpo.
    private long UsuarioId => HttpContext.GetPedidosAuthUser()!.UsuarioId;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ListaDeseoResponseDto>>> GetMia(CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;
        var lista = await _context.ListasDeseos.AsNoTracking()
            .Where(l => l.UsuarioId == usuarioId)
            .OrderByDescending(l => l.CreadoEn)
            .Select(l => new ListaDeseoResponseDto(l.ListaDeseoId, l.VarianteId, l.CreadoEn))
            .ToListAsync(cancellationToken);

        return Ok(lista);
    }

    [HttpPost]
    public async Task<ActionResult<ListaDeseoResponseDto>> Agregar(
        AgregarDeseoDto dto,
        CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;

        if (!await _context.ProductosVariantes.AnyAsync(v => v.VarianteId == dto.VarianteId, cancellationToken))
            return NotFound(new { mensaje = "Variante no encontrada." });

        if (await _context.ListasDeseos.AnyAsync(
                l => l.UsuarioId == usuarioId && l.VarianteId == dto.VarianteId, cancellationToken))
            return Conflict(new { mensaje = "La variante ya está en tu lista de deseos." });

        var deseo = new ListaDeseo
        {
            UsuarioId = usuarioId,
            VarianteId = dto.VarianteId,
            CreadoEn = DateTime.UtcNow
        };
        _context.ListasDeseos.Add(deseo);
        await _context.SaveChangesAsync(cancellationToken);

        return StatusCode(StatusCodes.Status201Created,
            new ListaDeseoResponseDto(deseo.ListaDeseoId, deseo.VarianteId, deseo.CreadoEn));
    }

    [HttpDelete("{varianteId:long}")]
    public async Task<IActionResult> Quitar(long varianteId, CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;
        var deseo = await _context.ListasDeseos.FirstOrDefaultAsync(
            l => l.UsuarioId == usuarioId && l.VarianteId == varianteId, cancellationToken);
        if (deseo is null) return NotFound();

        _context.ListasDeseos.Remove(deseo);
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}