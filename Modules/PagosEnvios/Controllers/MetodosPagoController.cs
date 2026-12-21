
using Backend.Data;
using Backend.Modules.PagosEnvios.DTOs;
using Backend.Modules.PagosEnvios.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PagosEnvios.Controllers;

[ApiController]
[Route("api/[controller]")]
[AppAuthorize(SoloAdminPlataforma = true)]
public class MetodosPagoController : ControllerBase
{
    private readonly AppDbContext _context;

    public MetodosPagoController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<MetodoPagoResponseDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var metodos = await _context.MetodosPago
            .AsNoTracking()
            .Select(m => new MetodoPagoResponseDto(
                m.MetodoPagoId,
                m.Codigo,
                m.Nombre,
                m.Proveedor,
                m.Activo))
            .ToListAsync(cancellationToken);

        return Ok(metodos);
    }

    [HttpGet("{id:int}")]
    [AppAllowAnonymous]
    public async Task<ActionResult<MetodoPagoResponseDto>> GetById(
        short id,
        CancellationToken cancellationToken)
    {
        var metodo = await _context.MetodosPago
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.MetodoPagoId == id, cancellationToken);

        if (metodo is null)
            return NotFound(new { mensaje = "Método de pago no encontrado." });

        return Ok(new MetodoPagoResponseDto(
            metodo.MetodoPagoId,
            metodo.Codigo,
            metodo.Nombre,
            metodo.Proveedor,
            metodo.Activo));
    }

    [HttpPost]
    public async Task<ActionResult<MetodoPagoResponseDto>> Create(
        [FromBody] MetodoPagoCreateDto input,
        CancellationToken cancellationToken)
    {
        var codigo = input.Codigo.Trim().ToUpperInvariant();

        var existe = await _context.MetodosPago
            .AnyAsync(m => m.Codigo == codigo, cancellationToken);

        if (existe)
            return Conflict(new { mensaje = "El código ya está registrado." });

        var metodo = new MetodoPago
        {
            Codigo = codigo,
            Nombre = input.Nombre.Trim(),
            Proveedor = input.Proveedor.Trim(),
            Activo = true
        };

        _context.MetodosPago.Add(metodo);
        await _context.SaveChangesAsync(cancellationToken);

        var response = new MetodoPagoResponseDto(
            metodo.MetodoPagoId,
            metodo.Codigo,
            metodo.Nombre,
            metodo.Proveedor,
            metodo.Activo);

        return CreatedAtAction(nameof(GetById),
            new { id = metodo.MetodoPagoId }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MetodoPagoResponseDto>> Update(
        short id,
        [FromBody] MetodoPagoUpdateDto input,
        CancellationToken cancellationToken)
    {
        var metodo = await _context.MetodosPago
            .FirstOrDefaultAsync(m => m.MetodoPagoId == id, cancellationToken);

        if (metodo is null)
            return NotFound(new { mensaje = "Método de pago no encontrado." });

        metodo.Nombre = input.Nombre.Trim();
        metodo.Proveedor = input.Proveedor.Trim();
        metodo.Activo = input.Activo;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(new MetodoPagoResponseDto(
            metodo.MetodoPagoId,
            metodo.Codigo,
            metodo.Nombre,
            metodo.Proveedor,
            metodo.Activo));
    }
}
