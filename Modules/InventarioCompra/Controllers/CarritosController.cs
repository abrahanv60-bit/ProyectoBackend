using Backend.Data;
using Backend.Modules.Catalogo.Entities;
using Backend.Modules.InventarioCompra.DTOs;
using Backend.Modules.InventarioCompra.Entities;
using Backend.Modules.InventarioCompra.Services;
using Backend.Modules.UsuariosSeguridad.Services;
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
    private readonly JwtTokenService _jwtTokenService;
    private readonly CarritoMergeService _carritoMergeService;

    public CarritosController(
        AppDbContext context,
        JwtTokenService jwtTokenService,
        CarritoMergeService carritoMergeService)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _carritoMergeService = carritoMergeService;
    }

    [HttpPost("fusionar")]
    [AppAuthorize]
    public async Task<ActionResult<CarritoResponseDto>> Fusionar(
        [FromBody] FusionarCarritoDto? dto,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var tokenInvitado = !string.IsNullOrWhiteSpace(dto?.TokenSesion)
            ? dto.TokenSesion.Trim()
            : Request.Headers[HeaderToken].ToString().Trim();

        if (string.IsNullOrWhiteSpace(tokenInvitado))
            return BadRequest(new { mensaje = "Envía el token del carrito invitado en el cuerpo ('tokenSesion') o en el encabezado 'X-Token-Sesion'." });

        await _carritoMergeService.FusionarCarritoInvitadoAsync(
            currentUser.UsuarioId,
            tokenInvitado,
            cancellationToken);

        var carritoActual = await BuscarActivoConNavegacionAsync(currentUser.UsuarioId, null, cancellationToken);
        if (carritoActual is null)
            return NotFound(new { mensaje = "No quedaron ítems disponibles tras intentar fusionar el carrito." });

        return Ok(await ConstruirDtoAsync(carritoActual, cancellationToken));
    }

    [HttpGet("actual")]
    public async Task<ActionResult<CarritoResponseDto>> GetActual(CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = await IdentificarAsync(cancellationToken);
        if (error is not null) return Unauthorized(new { mensaje = error });

        var carrito = await BuscarActivoConNavegacionAsync(usuarioId, token, cancellationToken);
        if (carrito is null)
            return NotFound(new { mensaje = "No hay un carrito activo." });

        return Ok(await ConstruirDtoAsync(carrito, cancellationToken));
    }

    [HttpPost("actual/detalles")]
    public async Task<ActionResult<CarritoResponseDto>> Agregar(
        AgregarDetalleCarritoDto dto,
        CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = await IdentificarAsync(cancellationToken);
        if (error is not null) return Unauthorized(new { mensaje = error });

        var varianteInfo = await _context.ProductosVariantes
            .AsNoTracking()
            .Where(v => v.VarianteId == dto.VarianteId)
            .Select(v => new { v.Activa, ProductoEstado = v.Producto.Estado })
            .FirstOrDefaultAsync(cancellationToken);

        if (varianteInfo is null)
            return NotFound(new { mensaje = $"Variante con ID {dto.VarianteId} no encontrada." });

        if (!varianteInfo.Activa || varianteInfo.ProductoEstado != "PUBLICADO")
            return BadRequest(new { mensaje = "La variante no está disponible para la compra." });

        var carrito = await BuscarActivoAsync(usuarioId, token, cancellationToken);
        if (carrito is null)
        {
            carrito = new Carrito
            {
                UsuarioId = usuarioId,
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

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new { mensaje = "Conflicto al actualizar el carrito activo. Intenta nuevamente." });
        }

        var recargado = await ObtenerCarritoConNavegacionPorIdAsync(carrito.CarritoId, cancellationToken);
        return Ok(await ConstruirDtoAsync(recargado, cancellationToken));
    }

    [HttpPut("actual/detalles/{detalleId:long}")]
    public async Task<ActionResult<CarritoResponseDto>> Actualizar(
        long detalleId,
        ActualizarDetalleCarritoDto dto,
        CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = await IdentificarAsync(cancellationToken);
        if (error is not null) return Unauthorized(new { mensaje = error });

        var carrito = await BuscarActivoAsync(usuarioId, token, cancellationToken);
        var detalle = carrito?.Detalles.FirstOrDefault(d => d.CarritoDetalleId == detalleId);
        if (carrito is null || detalle is null) return NotFound();

        detalle.Cantidad = dto.Cantidad;
        carrito.ActualizadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        var recargado = await ObtenerCarritoConNavegacionPorIdAsync(carrito.CarritoId, cancellationToken);
        return Ok(await ConstruirDtoAsync(recargado, cancellationToken));
    }

    [HttpDelete("actual/detalles/{detalleId:long}")]
    public async Task<IActionResult> Quitar(long detalleId, CancellationToken cancellationToken)
    {
        var (usuarioId, token, error) = await IdentificarAsync(cancellationToken);
        if (error is not null) return Unauthorized(new { mensaje = error });

        var carrito = await BuscarActivoAsync(usuarioId, token, cancellationToken);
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
        var (usuarioId, token, error) = await IdentificarAsync(cancellationToken);
        if (error is not null) return Unauthorized(new { mensaje = error });

        var carrito = await BuscarActivoAsync(usuarioId, token, cancellationToken);
        if (carrito is null) return NotFound();

        carrito.Estado = CarritoEstados.ABANDONADO;
        carrito.ActualizadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<(long? UsuarioId, string? Token, string? Error)> IdentificarAsync(CancellationToken cancellationToken)
    {
        var auth = Request.Headers.Authorization.ToString();
        if (auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var (valido, error, usuarioId) =
                _jwtTokenService.ValidarToken(auth["Bearer ".Length..].Trim());

            if (!valido)
                return (null, null, error ?? "Token inválido.");

            var usuarioActivo = await _context.Usuarios
                .AsNoTracking()
                .AnyAsync(u => u.UsuarioId == usuarioId && u.Estado == "ACTIVO", cancellationToken);

            return usuarioActivo
                ? (usuarioId, null, null)
                : (null, null, "El usuario del token no existe o no se encuentra activo.");
        }

        var token = Request.Headers[HeaderToken].ToString();
        return (null, string.IsNullOrWhiteSpace(token) ? null : token, null);
    }

    private Task<Carrito?> BuscarActivoAsync(long? usuarioId, string? token, CancellationToken cancellationToken)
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

    private Task<Carrito?> BuscarActivoConNavegacionAsync(
        long? usuarioId,
        string? token,
        CancellationToken cancellationToken)
    {
        if (usuarioId is null && token is null) return Task.FromResult<Carrito?>(null);

        var query = ConsultaCarritoEnriquecido()
            .Where(c => c.Estado == CarritoEstados.ACTIVO);

        query = usuarioId is not null
            ? query.Where(c => c.UsuarioId == usuarioId)
            : query.Where(c => c.UsuarioId == null && c.TokenSesion == token);

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    private Task<Carrito> ObtenerCarritoConNavegacionPorIdAsync(
        long carritoId,
        CancellationToken cancellationToken) =>
        ConsultaCarritoEnriquecido()
            .FirstAsync(c => c.CarritoId == carritoId, cancellationToken);

    private IQueryable<Carrito> ConsultaCarritoEnriquecido() =>
        _context.Carritos
            .AsNoTracking()
            .Include(c => c.Detalles)
                .ThenInclude(d => d.Variante)
                    .ThenInclude(v => v.Producto)
                        .ThenInclude(p => p.Tienda)
            .Include(c => c.Detalles)
                .ThenInclude(d => d.Variante)
                    .ThenInclude(v => v.Producto)
                        .ThenInclude(p => p.ProductosImagenes)
            .AsSplitQuery();

    private async Task<CarritoResponseDto> ConstruirDtoAsync(
        Carrito carrito,
        CancellationToken cancellationToken)
    {
        var varianteIds = carrito.Detalles
            .Select(d => d.VarianteId)
            .Distinct()
            .ToList();

        var stockPorVariante = varianteIds.Count == 0
            ? new Dictionary<long, int>()
            : await _context.Inventarios
                .AsNoTracking()
                .Where(i => varianteIds.Contains(i.VarianteId) && i.Almacen.Activo)
                .GroupBy(i => i.VarianteId)
                .Select(g => new { VarianteId = g.Key, Stock = g.Sum(i => i.StockDisponible) })
                .ToDictionaryAsync(x => x.VarianteId, x => x.Stock, cancellationToken);

        var detallesDto = carrito.Detalles
            .OrderBy(d => d.CarritoDetalleId)
            .Select(d =>
            {
                var v = d.Variante;
                var p = v.Producto;
                var t = p.Tienda;
                var imagenUrl = ResolverImagenPrincipal(p.ProductosImagenes, d.VarianteId);
                var stock = stockPorVariante.GetValueOrDefault(d.VarianteId, 0);
                var subtotalLinea = Math.Round(v.Precio * d.Cantidad, 2, MidpointRounding.AwayFromZero);
                var disponible = v.Activa && p.Estado == "PUBLICADO" && t.Estado == "ACTIVA" && stock >= d.Cantidad;

                return new CarritoDetalleResponseDto(
                    d.CarritoDetalleId,
                    d.VarianteId,
                    p.ProductoId,
                    p.Nombre,
                    p.Slug,
                    v.Sku,
                    v.Precio,
                    v.PrecioComparacion,
                    imagenUrl,
                    t.TiendaId,
                    t.NombreTienda,
                    t.Slug,
                    d.Cantidad,
                    subtotalLinea,
                    stock,
                    disponible,
                    d.AgregadoEn);
            })
            .ToList();

        var totalItems = detallesDto.Sum(d => d.Cantidad);
        var subtotal = Math.Round(detallesDto.Sum(d => d.SubtotalLinea), 2, MidpointRounding.AwayFromZero);

        return new CarritoResponseDto(
            carrito.CarritoId,
            carrito.UsuarioId,
            carrito.TokenSesion,
            carrito.Estado.ToString(),
            totalItems,
            subtotal,
            carrito.CreadoEn,
            carrito.ActualizadoEn,
            detallesDto);
    }

    internal static string? ResolverImagenPrincipal(
        ICollection<ProductosImagenes> imagenes,
        long varianteId)
    {
        if (imagenes.Count == 0)
            return null;

        var ordenadas = imagenes
            .OrderBy(i => i.Orden)
            .ThenBy(i => i.ImagenId)
            .ToList();

        return (ordenadas.FirstOrDefault(i => i.VarianteId == varianteId)
            ?? ordenadas.FirstOrDefault(i => i.EsPortada)
            ?? ordenadas[0]).Url;
    }
}
