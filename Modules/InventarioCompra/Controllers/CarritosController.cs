using Backend.Data;
using Backend.Modules.InventarioCompra.DTOs;
using Backend.Modules.InventarioCompra.Entities;
using Backend.Modules.PedidosPromociones.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.InventarioCompra.Controllers;

// Usuario con sesión: envía "Authorization: Bearer <token>".
// Invitado: envía "X-Token-Sesion" con el token que devolvió su primer carrito.
[ApiController]
[Route("api/carritos")]
public class CarritosController : ControllerBase
{
    private const string HeaderToken = "X-Token-Sesion";
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;

    public CarritosController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    [HttpGet("actual")]
    public async Task<ActionResult<CarritoResponseDto>> GetActual(CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = Identificar();
        if (error is not null) return Unauthorized(new { mensaje = error });

        var carrito = await BuscarActivo(usuarioId, token, cancellationToken);
        return carrito is null ? NotFound(new { mensaje = "No hay un carrito activo." }) : Ok(ToDto(carrito));
    }

    [HttpPost("actual/detalles")]
    public async Task<ActionResult<CarritoResponseDto>> Agregar(
        AgregarDetalleCarritoDto dto,
        CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = Identificar();
        if (error is not null) return Unauthorized(new { mensaje = error });

        var disponible = await _context.ProductosVariantes.AnyAsync(
            v => v.VarianteId == dto.VarianteId && v.Activa && v.Producto.Estado == "PUBLICADO",
            cancellationToken);
        if (!disponible) return BadRequest(new { mensaje = "La variante no está disponible." });

        var carrito = await BuscarActivo(usuarioId, token, cancellationToken);
        if (carrito is null)
        {
            carrito = new Carrito
            {
                UsuarioId = usuarioId,
                // token_sesion es único: cada carrito de invitado recibe uno nuevo.
                TokenSesion = usuarioId is null ? Guid.NewGuid().ToString("N") : null,
                CreadoEn = DateTime.UtcNow
            };
            _context.Carritos.Add(carrito);
        }

        var detalle = carrito.Detalles.FirstOrDefault(d => d.VarianteId == dto.VarianteId);
        if (detalle is null)
            carrito.Detalles.Add(new CarritoDetalle { VarianteId = dto.VarianteId, Cantidad = dto.Cantidad });
        else
            detalle.Cantidad += dto.Cantidad;

        carrito.ActualizadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(carrito));
    }

    [HttpPut("actual/detalles/{detalleId:long}")]
    public async Task<ActionResult<CarritoResponseDto>> Actualizar(
        long detalleId,
        ActualizarDetalleCarritoDto dto,
        CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = Identificar();
        if (error is not null) return Unauthorized(new { mensaje = error });

        var carrito = await BuscarActivo(usuarioId, token, cancellationToken);
        var detalle = carrito?.Detalles.FirstOrDefault(d => d.CarritoDetalleId == detalleId);
        if (carrito is null || detalle is null) return NotFound();

        detalle.Cantidad = dto.Cantidad;
        carrito.ActualizadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return Ok(ToDto(carrito));
    }

    [HttpDelete("actual/detalles/{detalleId:long}")]
    public async Task<IActionResult> Quitar(long detalleId, CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = Identificar();
        if (error is not null) return Unauthorized(new { mensaje = error });

        var carrito = await BuscarActivo(usuarioId, token, cancellationToken);
        var detalle = carrito?.Detalles.FirstOrDefault(d => d.CarritoDetalleId == detalleId);
        if (carrito is null || detalle is null) return NotFound();

        _context.CarritosDetalles.Remove(detalle);
        carrito.ActualizadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("actual")]
    public async Task<IActionResult> Abandonar(CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = Identificar();
        if (error is not null) return Unauthorized(new { mensaje = error });

        var carrito = await BuscarActivo(usuarioId, token, cancellationToken);
        if (carrito is null) return NotFound();

        carrito.Estado = CarritoEstados.ABANDONADO;
        carrito.ActualizadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private (long? UsuarioId, string? Token, string? Error) Identificar()
    {
        var auth = Request.Headers.Authorization.ToString();
        if (auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var (valido, error, usuarioId) =
                PedidosJwtService.ValidarToken(_configuration, auth["Bearer ".Length..].Trim());
            return valido ? (usuarioId, null, null) : (null, null, error ?? "Token inválido.");
        }

        var token = Request.Headers[HeaderToken].ToString();
        return (null, string.IsNullOrWhiteSpace(token) ? null : token, null);
    }

    private Task<Carrito?> BuscarActivo(long? usuarioId, string? token, CancellationToken cancellationToken)
    {
        if (usuarioId is null && token is null) return Task.FromResult<Carrito?>(null);

        var query = _context.Carritos
            .Include(c => c.Detalles)
            .Where(c => c.Estado == CarritoEstados.ACTIVO);

        query = usuarioId is not null
            ? query.Where(c => c.UsuarioId == usuarioId)
            : query.Where(c => c.UsuarioId == null && c.TokenSesion == token);

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    private static CarritoResponseDto ToDto(Carrito c) => new(
        c.CarritoId, c.UsuarioId, c.TokenSesion, c.Estado.ToString(), c.CreadoEn, c.ActualizadoEn,
        c.Detalles
            .Select(d => new CarritoDetalleResponseDto(d.CarritoDetalleId, d.VarianteId, d.Cantidad, d.AgregadoEn))
            .ToList());
}