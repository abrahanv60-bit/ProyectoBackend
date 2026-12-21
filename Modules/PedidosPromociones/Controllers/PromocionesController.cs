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
public class PromocionesController : ControllerBase
{
    private static readonly HashSet<string> TiposDescuentoPermitidos = ["PORCENTAJE", "MONTO_FIJO", "ENVIO_GRATIS"];
    private readonly AppDbContext _context;

    public PromocionesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<PromocionResponseDto>>> GetAll(
        [FromQuery] long? tiendaId,
        [FromQuery] bool? activa,
        [FromQuery] bool soloVigentes = false,
        CancellationToken cancellationToken = default)
    {
        var ahora = DateTime.UtcNow;
        var query = _context.Promociones
            .AsNoTracking()
            .Include(p => p.Tienda)
            .AsQueryable();

        if (tiendaId.HasValue)
            query = query.Where(p => p.TiendaId == tiendaId.Value);

        if (activa.HasValue)
            query = query.Where(p => p.Activa == activa.Value);

        if (soloVigentes)
        {
            query = query.Where(p => p.Activa
                && p.FechaInicio <= ahora
                && p.FechaFin >= ahora
                && (!p.UsosMaximos.HasValue || p.UsosActuales < p.UsosMaximos.Value));
        }

        var promociones = await query
            .OrderByDescending(p => p.PromocionId)
            .ToListAsync(cancellationToken);

        return Ok(promociones.Select(p => PedidosPromocionesHelper.ToPromocionDto(p, ahora)));
    }

    [HttpGet("{id:long}")]
    [AppAllowAnonymous]
    public async Task<ActionResult<PromocionResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var promocion = await _context.Promociones
            .AsNoTracking()
            .Include(p => p.Tienda)
            .FirstOrDefaultAsync(p => p.PromocionId == id, cancellationToken);

        if (promocion is null)
            return NotFound(new { mensaje = $"Promoción con ID {id} no encontrada." });

        return Ok(PedidosPromocionesHelper.ToPromocionDto(promocion, DateTime.UtcNow));
    }

    [HttpPost]
    public async Task<ActionResult<PromocionResponseDto>> Create(
        [FromBody] PromocionRequestDto input,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var permisoError = ValidarPermisoGestionPromocion(currentUser, input.TiendaId);
        if (permisoError is not null)
            return permisoError;

        if (input.TiendaId.HasValue)
        {
            var tiendaExiste = await _context.Tiendas
                .AnyAsync(t => t.TiendaId == input.TiendaId.Value, cancellationToken);
            if (!tiendaExiste)
                return NotFound(new { mensaje = $"Tienda con ID {input.TiendaId.Value} no encontrada." });
        }

        var error = ValidarDatosPromocion(input);
        if (error is not null)
            return BadRequest(new { mensaje = error });

        var codigoCupon = string.IsNullOrWhiteSpace(input.CodigoCupon)
            ? null
            : input.CodigoCupon.Trim().ToUpperInvariant();

        if (codigoCupon is not null)
        {
            var cuponExiste = await _context.Promociones
                .AnyAsync(p => p.CodigoCupon == codigoCupon, cancellationToken);

            if (cuponExiste)
                return Conflict(new { mensaje = $"Ya existe una promoción con el cupón '{codigoCupon}'." });
        }

        var promocion = new Promocion
        {
            TiendaId = input.TiendaId,
            Nombre = input.Nombre.Trim(),
            CodigoCupon = codigoCupon,
            TipoDescuento = input.TipoDescuento.Trim().ToUpperInvariant(),
            ValorDescuento = input.ValorDescuento,
            MontoMinimoCompra = input.MontoMinimoCompra,
            FechaInicio = DateTime.SpecifyKind(input.FechaInicio, DateTimeKind.Utc),
            FechaFin = DateTime.SpecifyKind(input.FechaFin, DateTimeKind.Utc),
            UsosMaximos = input.UsosMaximos,
            UsosActuales = 0,
            Activa = input.Activa
        };

        _context.Promociones.Add(promocion);
        await _context.SaveChangesAsync(cancellationToken);

        var creada = await _context.Promociones
            .AsNoTracking()
            .Include(p => p.Tienda)
            .FirstAsync(p => p.PromocionId == promocion.PromocionId, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = promocion.PromocionId },
            PedidosPromocionesHelper.ToPromocionDto(creada, DateTime.UtcNow));
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<PromocionResponseDto>> Update(
        long id,
        [FromBody] PromocionRequestDto input,
        CancellationToken cancellationToken)
    {
        var promocion = await _context.Promociones
            .FirstOrDefaultAsync(p => p.PromocionId == id, cancellationToken);

        if (promocion is null)
            return NotFound(new { mensaje = $"Promoción con ID {id} no encontrada." });

        var currentUser = HttpContext.GetAuthUser()!;
        var permisoActualError = ValidarPermisoGestionPromocion(currentUser, promocion.TiendaId);
        if (permisoActualError is not null)
            return permisoActualError;

        var permisoDestinoError = ValidarPermisoGestionPromocion(currentUser, input.TiendaId);
        if (permisoDestinoError is not null)
            return permisoDestinoError;

        if (input.TiendaId.HasValue)
        {
            var tiendaExiste = await _context.Tiendas
                .AnyAsync(t => t.TiendaId == input.TiendaId.Value, cancellationToken);
            if (!tiendaExiste)
                return NotFound(new { mensaje = $"Tienda con ID {input.TiendaId.Value} no encontrada." });
        }

        var error = ValidarDatosPromocion(input);
        if (error is not null)
            return BadRequest(new { mensaje = error });

        if (input.UsosMaximos.HasValue && input.UsosMaximos.Value < promocion.UsosActuales)
        {
            return BadRequest(new
            {
                mensaje = $"UsosMaximos ({input.UsosMaximos.Value}) no puede ser menor que UsosActuales ({promocion.UsosActuales})."
            });
        }

        var codigoCupon = string.IsNullOrWhiteSpace(input.CodigoCupon)
            ? null
            : input.CodigoCupon.Trim().ToUpperInvariant();

        if (codigoCupon is not null)
        {
            var cuponDuplicado = await _context.Promociones
                .AnyAsync(p => p.CodigoCupon == codigoCupon && p.PromocionId != id, cancellationToken);

            if (cuponDuplicado)
                return Conflict(new { mensaje = $"El cupón '{codigoCupon}' ya pertenece a otra promoción." });
        }

        promocion.TiendaId = input.TiendaId;
        promocion.Nombre = input.Nombre.Trim();
        promocion.CodigoCupon = codigoCupon;
        promocion.TipoDescuento = input.TipoDescuento.Trim().ToUpperInvariant();
        promocion.ValorDescuento = input.ValorDescuento;
        promocion.MontoMinimoCompra = input.MontoMinimoCompra;
        promocion.FechaInicio = DateTime.SpecifyKind(input.FechaInicio, DateTimeKind.Utc);
        promocion.FechaFin = DateTime.SpecifyKind(input.FechaFin, DateTimeKind.Utc);
        promocion.UsosMaximos = input.UsosMaximos;
        promocion.Activa = input.Activa;

        await _context.SaveChangesAsync(cancellationToken);

        var actualizada = await _context.Promociones
            .AsNoTracking()
            .Include(p => p.Tienda)
            .FirstAsync(p => p.PromocionId == id, cancellationToken);

        return Ok(PedidosPromocionesHelper.ToPromocionDto(actualizada, DateTime.UtcNow));
    }

    [HttpPatch("{id:long}/desactivar")]
    public async Task<ActionResult<PromocionResponseDto>> Desactivar(long id, CancellationToken cancellationToken)
    {
        var promocion = await _context.Promociones
            .Include(p => p.Tienda)
            .FirstOrDefaultAsync(p => p.PromocionId == id, cancellationToken);

        if (promocion is null)
            return NotFound(new { mensaje = $"Promoción con ID {id} no encontrada." });

        var currentUser = HttpContext.GetAuthUser()!;
        var permisoError = ValidarPermisoGestionPromocion(currentUser, promocion.TiendaId);
        if (permisoError is not null)
            return permisoError;

        promocion.Activa = false;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(PedidosPromocionesHelper.ToPromocionDto(promocion, DateTime.UtcNow));
    }

    [HttpPost("validar-cupon")]
    public async Task<ActionResult<ValidarCuponResponseDto>> ValidarCupon(
        [FromBody] ValidarCuponRequestDto input,
        CancellationToken cancellationToken)
    {
        if (input.SubtotalCompra < 0 || input.CostoEnvio < 0)
            return BadRequest(new { mensaje = "El subtotal y costo de envío no pueden ser negativos." });

        var codigo = input.CodigoCupon.Trim().ToUpperInvariant();
        var promocion = await _context.Promociones
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.CodigoCupon == codigo, cancellationToken);

        if (promocion is null)
            return NotFound(new { mensaje = $"Cupón '{codigo}' no encontrado." });

        var ahora = DateTime.UtcNow;
        var (valida, error) = PedidosPromocionesHelper.ValidarPromocionParaUso(
            promocion,
            input.SubtotalCompra,
            input.TiendaId,
            ahora);

        if (!valida)
            return BadRequest(new { valido = false, mensaje = error });

        var descuentoCalculado = PedidosPromocionesHelper.CalcularDescuentoPromocion(
            promocion,
            input.SubtotalCompra,
            input.CostoEnvio);

        return Ok(new ValidarCuponResponseDto
        {
            Valido = true,
            PromocionId = promocion.PromocionId,
            TiendaId = promocion.TiendaId,
            Nombre = promocion.Nombre,
            CodigoCupon = promocion.CodigoCupon,
            TipoDescuento = promocion.TipoDescuento,
            ValorDescuento = promocion.ValorDescuento,
            DescuentoCalculado = descuentoCalculado
        });
    }

    private static ObjectResult? ValidarPermisoGestionPromocion(AuthUser currentUser, long? tiendaId)
    {
        if (!tiendaId.HasValue)
        {
            return currentUser.EsAdminPlataforma
                ? null
                : AuthHelper.ForbiddenResult("Solo un administrador de plataforma puede gestionar promociones globales.");
        }

        return currentUser.PuedeGestionarTienda(tiendaId.Value)
            ? null
            : AuthHelper.ForbiddenResult("No tienes permiso para gestionar promociones de esta tienda.");
    }

    private static string? ValidarDatosPromocion(PromocionRequestDto input)
    {
        var tipo = input.TipoDescuento.Trim().ToUpperInvariant();
        if (!TiposDescuentoPermitidos.Contains(tipo))
            return "Tipo de descuento inválido. Valores permitidos: PORCENTAJE, MONTO_FIJO, ENVIO_GRATIS.";

        if (input.ValorDescuento < 0)
            return "El valor de descuento no puede ser negativo.";

        if (tipo == "PORCENTAJE" && input.ValorDescuento > 100)
            return "Un descuento porcentual no puede ser mayor a 100.";

        if (input.MontoMinimoCompra.HasValue && input.MontoMinimoCompra.Value < 0)
            return "El monto mínimo de compra no puede ser negativo.";

        if (input.FechaFin <= input.FechaInicio)
            return "La fecha de fin debe ser posterior a la fecha de inicio.";

        if (input.UsosMaximos.HasValue && input.UsosMaximos.Value <= 0)
            return "Los usos máximos deben ser mayores que cero.";

        return null;
    }
}
