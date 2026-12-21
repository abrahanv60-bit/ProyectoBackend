using System.Text.Json;
using Backend.Data;
using Backend.Modules.InventarioCompra.Entities;
using Backend.Modules.PagosEnvios.Entities;
using Backend.Modules.PedidosPromociones.DTOs;
using Backend.Modules.PedidosPromociones.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PedidosPromociones.Services;

public sealed record WorkflowResult<T>(
    bool Exito,
    int StatusCode,
    string? MensajeError,
    T? Data)
{
    public static WorkflowResult<T> Ok(T data) => new(true, StatusCodes.Status200OK, null, data);
    public static WorkflowResult<T> Created(T data) => new(true, StatusCodes.Status201Created, null, data);
    public static WorkflowResult<T> BadRequest(string mensaje) => new(false, StatusCodes.Status400BadRequest, mensaje, default);
    public static WorkflowResult<T> Forbidden(string mensaje) => new(false, StatusCodes.Status403Forbidden, mensaje, default);
    public static WorkflowResult<T> NotFound(string mensaje) => new(false, StatusCodes.Status404NotFound, mensaje, default);
    public static WorkflowResult<T> Conflict(string mensaje) => new(false, StatusCodes.Status409Conflict, mensaje, default);
}

public sealed class OrderWorkflowService
{
    public const string RefTipoPedidoEmpresa = "PEDIDO_EMPRESA";

    private static readonly string[] CodigosCancelado = ["CANCELADO", "ANULADO"];
    private static readonly string[] CodigosDespachadoOEntregado = ["EN_TRANSITO", "ENVIADO", "DESPACHADO", "ENTREGADO", "COMPLETADO"];

    private readonly AppDbContext _context;

    public OrderWorkflowService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<WorkflowResult<PedidoResponseDto>> CheckoutDesdeCarritoAsync(
        long usuarioId,
        CheckoutCarritoRequestDto input,
        CancellationToken cancellationToken)
    {
        var carrito = await _context.Carritos
            .Include(c => c.Detalles)
            .FirstOrDefaultAsync(
                c => c.UsuarioId == usuarioId && c.Estado == CarritoEstados.ACTIVO,
                cancellationToken);

        if (carrito is null || carrito.Detalles.Count == 0)
            return WorkflowResult<PedidoResponseDto>.BadRequest("No tienes un carrito activo con productos para realizar el checkout.");

        var varianteIds = carrito.Detalles.Select(d => d.VarianteId).Distinct().ToList();
        var variantesTienda = await _context.ProductosVariantes
            .AsNoTracking()
            .Where(v => varianteIds.Contains(v.VarianteId))
            .Select(v => new { v.VarianteId, v.Producto.TiendaId })
            .ToDictionaryAsync(v => v.VarianteId, v => v.TiendaId, cancellationToken);

        foreach (var det in carrito.Detalles)
        {
            if (!variantesTienda.ContainsKey(det.VarianteId))
                return WorkflowResult<PedidoResponseDto>.NotFound($"La variante {det.VarianteId} del carrito ya no existe.");
        }

        var opcionesPorTienda = input.OpcionesPorTienda
            .GroupBy(o => o.TiendaId)
            .ToDictionary(g => g.Key, g => g.First());

        long? promocionGlobalId = input.PromocionId;
        if (!promocionGlobalId.HasValue && !string.IsNullOrWhiteSpace(input.CodigoCuponGlobal))
        {
            var cuponGlobal = input.CodigoCuponGlobal.Trim().ToUpperInvariant();
            var promoGlobal = await _context.Promociones
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.CodigoCupon == cuponGlobal, cancellationToken);

            if (promoGlobal is null)
                return WorkflowResult<PedidoResponseDto>.NotFound($"El cupón global '{cuponGlobal}' no existe.");

            promocionGlobalId = promoGlobal.PromocionId;
        }

        var subpedidosDto = new List<CrearSubpedidoItemDto>();

        foreach (var grupo in carrito.Detalles.GroupBy(d => variantesTienda[d.VarianteId]))
        {
            var tiendaId = grupo.Key;
            opcionesPorTienda.TryGetValue(tiendaId, out var opcionTienda);

            long? promoTiendaId = opcionTienda?.PromocionTiendaId;
            if (!promoTiendaId.HasValue && !string.IsNullOrWhiteSpace(opcionTienda?.CodigoCuponTienda))
            {
                var cuponTienda = opcionTienda.CodigoCuponTienda.Trim().ToUpperInvariant();
                var promoTienda = await _context.Promociones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.CodigoCupon == cuponTienda, cancellationToken);

                if (promoTienda is null)
                    return WorkflowResult<PedidoResponseDto>.NotFound($"El cupón '{cuponTienda}' para la tienda {tiendaId} no existe.");

                promoTiendaId = promoTienda.PromocionId;
            }

            subpedidosDto.Add(new CrearSubpedidoItemDto
            {
                TiendaId = tiendaId,
                CostoEnvio = opcionTienda?.CostoEnvio ?? 0.00m,
                PromocionTiendaId = promoTiendaId,
                Detalles = grupo.Select(d => new CrearDetalleItemDto
                {
                    VarianteId = d.VarianteId,
                    Cantidad = d.Cantidad
                }).ToList()
            });
        }

        var pedidoReq = new CrearPedidoRequestDto
        {
            UsuarioId = usuarioId,
            EstadoId = 0,
            PromocionId = promocionGlobalId,
            DireccionId = input.DireccionId,
            DireccionEnvio = string.IsNullOrWhiteSpace(input.DireccionEnvio) ? "{}" : input.DireccionEnvio,
            Moneda = string.IsNullOrWhiteSpace(input.Moneda) ? "USD" : input.Moneda,
            ComentarioInicial = string.IsNullOrWhiteSpace(input.ComentarioInicial)
                ? "Checkout desde carrito de compras."
                : input.ComentarioInicial,
            ConvertirCarritoActivo = true,
            Subpedidos = subpedidosDto
        };

        return await CrearPedidoTransaccionalAsync(
            usuarioObjetivoId: usuarioId,
            usuarioActorId: usuarioId,
            input: pedidoReq,
            carritoExplicito: carrito,
            cancellationToken: cancellationToken);
    }

    public Task<WorkflowResult<PedidoResponseDto>> CrearPedidoDirectoAsync(
        long usuarioObjetivoId,
        long usuarioActorId,
        CrearPedidoRequestDto input,
        CancellationToken cancellationToken)
    {
        return CrearPedidoTransaccionalAsync(
            usuarioObjetivoId,
            usuarioActorId,
            input,
            carritoExplicito: null,
            cancellationToken);
    }

    private async Task<WorkflowResult<PedidoResponseDto>> CrearPedidoTransaccionalAsync(
        long usuarioObjetivoId,
        long usuarioActorId,
        CrearPedidoRequestDto input,
        Carrito? carritoExplicito,
        CancellationToken cancellationToken)
    {
        if (input.Subpedidos.Count == 0)
            return WorkflowResult<PedidoResponseDto>.BadRequest("El pedido debe incluir al menos un sub-pedido por tienda.");

        if (string.IsNullOrWhiteSpace(input.Moneda) || input.Moneda.Trim().Length != 3)
            return WorkflowResult<PedidoResponseDto>.BadRequest("La moneda debe tener exactamente 3 caracteres ISO (ej. USD).");

        var tiendasDuplicadas = input.Subpedidos
            .GroupBy(s => s.TiendaId)
            .Any(g => g.Count() > 1);

        if (tiendasDuplicadas)
            return WorkflowResult<PedidoResponseDto>.BadRequest("No se permiten sub-pedidos duplicados para la misma tienda en un mismo pedido.");

        var (dirOk, dirError, direccionJson) = await ResolverDireccionEnvioJsonAsync(
            usuarioObjetivoId,
            input.DireccionId,
            input.DireccionEnvio,
            cancellationToken);

        if (!dirOk || direccionJson is null)
            return dirError!.Contains("no encontrada", StringComparison.OrdinalIgnoreCase)
                ? WorkflowResult<PedidoResponseDto>.NotFound(dirError)
                : WorkflowResult<PedidoResponseDto>.BadRequest(dirError!);

        var usuarioExiste = await _context.Usuarios
            .AsNoTracking()
            .AnyAsync(u => u.UsuarioId == usuarioObjetivoId && u.Estado == "ACTIVO", cancellationToken);

        if (!usuarioExiste)
            return WorkflowResult<PedidoResponseDto>.NotFound($"Usuario activo con ID {usuarioObjetivoId} no encontrado.");

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        EstadoPedido estadoGlobal;
        if (input.EstadoId > 0)
        {
            var encontrado = await _context.EstadosPedidos
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.EstadoId == input.EstadoId, cancellationToken);

            if (encontrado is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.NotFound($"Estado de pedido con ID {input.EstadoId} no encontrado.");
            }

            if (encontrado.Ambito != "GLOBAL" && encontrado.Ambito != "AMBOS")
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.BadRequest($"El estado '{encontrado.Codigo}' no aplica al ámbito GLOBAL.");
            }

            estadoGlobal = encontrado;
        }
        else
        {
            estadoGlobal = await ObtenerOAsegurarEstadoAsync(
                ["PENDIENTE", "CREADO", "PENDIENTE_PAGO"],
                codigoDefault: "PENDIENTE",
                nombreDefault: "Pendiente de pago",
                ambitoRequerido: "GLOBAL",
                ordenDefault: 1,
                cancellationToken);
        }

        var numeroPedido = string.IsNullOrWhiteSpace(input.NumeroPedido)
            ? $"PED-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}"
            : input.NumeroPedido.Trim().ToUpperInvariant();

        if (await _context.Pedidos.AnyAsync(p => p.NumeroPedido == numeroPedido, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return WorkflowResult<PedidoResponseDto>.Conflict($"Ya existe un pedido con el número '{numeroPedido}'.");
        }

        var tiendaIds = input.Subpedidos.Select(s => s.TiendaId).Distinct().ToList();
        var tiendasInfo = await _context.Tiendas
            .AsNoTracking()
            .Where(t => tiendaIds.Contains(t.TiendaId))
            .Select(t => new
            {
                t.TiendaId,
                t.NombreTienda,
                t.Estado,
                t.EmpresaId,
                t.SucursalPrincipalId,
                TasaComisionBase = t.Empresa.TasaComisionBase
            })
            .ToDictionaryAsync(t => t.TiendaId, cancellationToken);

        var varianteIds = input.Subpedidos
            .SelectMany(s => s.Detalles)
            .Select(d => d.VarianteId)
            .Distinct()
            .ToList();

        var variantesInfo = await _context.ProductosVariantes
            .AsNoTracking()
            .Where(v => varianteIds.Contains(v.VarianteId))
            .Select(v => new
            {
                v.VarianteId,
                v.Sku,
                v.Precio,
                v.Activa,
                ProductoNombre = v.Producto.Nombre,
                ProductoEstado = v.Producto.Estado,
                v.Producto.TiendaId
            })
            .ToDictionaryAsync(v => v.VarianteId, cancellationToken);

        var almacenIdsExplicito = input.Subpedidos
            .SelectMany(s => s.Detalles)
            .Where(d => d.AlmacenId.HasValue)
            .Select(d => d.AlmacenId!.Value)
            .Distinct()
            .ToList();

        var almacenesExplicitos = almacenIdsExplicito.Count == 0
            ? new Dictionary<long, (long EmpresaId, bool Activo)>()
            : await _context.Almacenes
                .AsNoTracking()
                .Where(a => almacenIdsExplicito.Contains(a.AlmacenId))
                .ToDictionaryAsync(a => a.AlmacenId, a => (a.EmpresaId, a.Activo), cancellationToken);

        var ahora = DateTime.UtcNow;
        var promocionesAIncrementar = new HashSet<long>();
        var subpedidosEntidad = new List<PedidoEmpresa>();
        var reservasPendientesRegistro = new List<(PedidoEmpresa Subpedido, long InventarioId, int Cantidad, int StockAnterior, int StockNuevo, string Sku)>();

        EstadoPedido? estadoSubpedidoDefault = null;

        foreach (var subDto in input.Subpedidos)
        {
            if (!tiendasInfo.TryGetValue(subDto.TiendaId, out var tienda))
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.NotFound($"Tienda con ID {subDto.TiendaId} no encontrada.");
            }

            if (!string.Equals(tienda.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase))
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.BadRequest($"La tienda '{tienda.NombreTienda}' (ID {tienda.TiendaId}) no está activa.");
            }

            if (subDto.CostoEnvio < 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.BadRequest($"El costo de envío de la tienda {subDto.TiendaId} no puede ser negativo.");
            }

            if (subDto.Detalles.Count == 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.BadRequest($"El sub-pedido de la tienda {subDto.TiendaId} debe incluir al menos un detalle.");
            }

            short estadoSubId;
            if (subDto.EstadoId.HasValue && subDto.EstadoId.Value > 0)
            {
                var estSub = await _context.EstadosPedidos
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.EstadoId == subDto.EstadoId.Value, cancellationToken);

                if (estSub is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.NotFound($"Estado de sub-pedido con ID {subDto.EstadoId.Value} no encontrado.");
                }

                if (estSub.Ambito != "SUBPEDIDO" && estSub.Ambito != "AMBOS")
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.BadRequest($"El estado '{estSub.Codigo}' no aplica al ámbito SUBPEDIDO.");
                }

                estadoSubId = estSub.EstadoId;
            }
            else if (estadoGlobal.Ambito == "AMBOS" || estadoGlobal.Ambito == "SUBPEDIDO")
            {
                estadoSubId = estadoGlobal.EstadoId;
            }
            else
            {
                estadoSubpedidoDefault ??= await ObtenerOAsegurarEstadoAsync(
                    ["PENDIENTE", "CREADO", "PENDIENTE_PAGO"],
                    codigoDefault: "PENDIENTE_SUB",
                    nombreDefault: "Pendiente",
                    ambitoRequerido: "SUBPEDIDO",
                    ordenDefault: 1,
                    cancellationToken);
                estadoSubId = estadoSubpedidoDefault.EstadoId;
            }

            // Comisión tomada autoritativamente desde Empresa.TasaComisionBase
            var subpedido = new PedidoEmpresa
            {
                TiendaId = subDto.TiendaId,
                EstadoId = estadoSubId,
                PromocionTiendaId = subDto.PromocionTiendaId,
                CostoEnvio = subDto.CostoEnvio,
                PorcentajeComisionAplicado = tienda.TasaComisionBase,
                CreadoEn = ahora
            };

            foreach (var detDto in subDto.Detalles)
            {
                if (!variantesInfo.TryGetValue(detDto.VarianteId, out var variante))
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.NotFound($"Variante con ID {detDto.VarianteId} no encontrada.");
                }

                if (variante.TiendaId != subDto.TiendaId)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.BadRequest($"La variante {detDto.VarianteId} no pertenece a la tienda {subDto.TiendaId}.");
                }

                if (!variante.Activa || !string.Equals(variante.ProductoEstado, "PUBLICADO", StringComparison.OrdinalIgnoreCase))
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.BadRequest(
                        $"El producto '{variante.ProductoNombre}' (SKU '{variante.Sku}') no se encuentra activo y publicado.");
                }

                if (detDto.Cantidad <= 0)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.BadRequest($"La cantidad para SKU '{variante.Sku}' debe ser mayor que cero.");
                }

                if (detDto.DescuentoLinea < 0 || detDto.ImpuestoLinea < 0)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.BadRequest($"Los descuentos e impuestos de línea para SKU '{variante.Sku}' no pueden ser negativos.");
                }

                var brutoTotalItem = Math.Round(detDto.Cantidad * variante.Precio, 2, MidpointRounding.AwayFromZero);
                if (detDto.DescuentoLinea > brutoTotalItem)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.BadRequest($"El descuento de línea para SKU '{variante.Sku}' no puede superar el importe bruto.");
                }

                if (detDto.AlmacenId.HasValue)
                {
                    if (!almacenesExplicitos.TryGetValue(detDto.AlmacenId.Value, out var almInfo))
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return WorkflowResult<PedidoResponseDto>.NotFound($"Almacén con ID {detDto.AlmacenId.Value} no encontrado.");
                    }

                    if (almInfo.EmpresaId != tienda.EmpresaId)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return WorkflowResult<PedidoResponseDto>.BadRequest($"El almacén {detDto.AlmacenId.Value} no pertenece a la empresa de la tienda {subDto.TiendaId}.");
                    }

                    if (!almInfo.Activo)
                    {
                        await transaction.RollbackAsync(cancellationToken);
                        return WorkflowResult<PedidoResponseDto>.BadRequest($"El almacén {detDto.AlmacenId.Value} se encuentra inactivo.");
                    }
                }

                // Reserva atómica de stock (StockDisponible -> StockReservado)
                var tramosReserva = await ReservarStockAtomicoAsync(
                    empresaId: tienda.EmpresaId,
                    sucursalPrincipalId: tienda.SucursalPrincipalId,
                    varianteId: variante.VarianteId,
                    almacenEspecificoId: detDto.AlmacenId,
                    cantidadRequerida: detDto.Cantidad,
                    ahoraUtc: ahora,
                    cancellationToken: cancellationToken);

                if (tramosReserva is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.Conflict(
                        $"Stock insuficiente para '{variante.ProductoNombre}' (SKU '{variante.Sku}'). Cantidad solicitada: {detDto.Cantidad}.");
                }

                var descuentoRestante = detDto.DescuentoLinea;
                var impuestoRestante = detDto.ImpuestoLinea;

                for (var idx = 0; idx < tramosReserva.Count; idx++)
                {
                    var tramo = tramosReserva[idx];
                    var esUltimo = idx == tramosReserva.Count - 1;

                    var descuentoTramo = esUltimo
                        ? descuentoRestante
                        : Math.Round(detDto.DescuentoLinea * tramo.Cantidad / detDto.Cantidad, 2, MidpointRounding.AwayFromZero);
                    descuentoRestante -= descuentoTramo;

                    var impuestoTramo = esUltimo
                        ? impuestoRestante
                        : Math.Round(detDto.ImpuestoLinea * tramo.Cantidad / detDto.Cantidad, 2, MidpointRounding.AwayFromZero);
                    impuestoRestante -= impuestoTramo;

                    var brutoTramo = Math.Round(tramo.Cantidad * variante.Precio, 2, MidpointRounding.AwayFromZero);
                    var subtotalLinea = Math.Round(Math.Max(0.00m, brutoTramo - descuentoTramo), 2, MidpointRounding.AwayFromZero);

                    subpedido.Detalles.Add(new PedidoDetalle
                    {
                        VarianteId = variante.VarianteId,
                        AlmacenId = tramo.AlmacenId,
                        NombreProducto = variante.ProductoNombre,
                        Sku = variante.Sku,
                        Cantidad = tramo.Cantidad,
                        PrecioUnitario = variante.Precio,
                        DescuentoLinea = descuentoTramo,
                        ImpuestoLinea = impuestoTramo,
                        SubtotalLinea = subtotalLinea
                    });

                    reservasPendientesRegistro.Add((
                        subpedido,
                        tramo.InventarioId,
                        tramo.Cantidad,
                        tramo.StockAnterior,
                        tramo.StockNuevo,
                        variante.Sku));
                }
            }

            var subtotalSub = subpedido.Detalles.Sum(d => d.SubtotalLinea);

            if (subDto.PromocionTiendaId.HasValue)
            {
                var promoTienda = await _context.Promociones
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PromocionId == subDto.PromocionTiendaId.Value, cancellationToken);

                if (promoTienda is null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.NotFound($"Promoción de tienda con ID {subDto.PromocionTiendaId.Value} no encontrada.");
                }

                var (promoValida, errPromo) = PedidosPromocionesHelper.ValidarPromocionParaUso(
                    promoTienda,
                    subtotalSub,
                    subDto.TiendaId,
                    ahora);

                if (!promoValida)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return WorkflowResult<PedidoResponseDto>.BadRequest(errPromo!);
                }

                subpedido.Descuento = PedidosPromocionesHelper.CalcularDescuentoPromocion(
                    promoTienda,
                    subtotalSub,
                    subpedido.CostoEnvio);

                promocionesAIncrementar.Add(promoTienda.PromocionId);
            }

            PedidosPromocionesHelper.RecalcularMontosSubpedido(subpedido);
            subpedidosEntidad.Add(subpedido);
        }

        var subtotalGeneral = subpedidosEntidad.Sum(s => s.Subtotal);
        var costoEnvioGeneral = subpedidosEntidad.Sum(s => s.CostoEnvio);
        var impuestosGeneral = subpedidosEntidad.Sum(s => s.Impuestos);
        var descuentoTiendas = subpedidosEntidad.Sum(s => s.Descuento);
        var descuentoGlobal = 0.00m;

        if (input.PromocionId.HasValue)
        {
            var promoGlobal = await _context.Promociones
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.PromocionId == input.PromocionId.Value, cancellationToken);

            if (promoGlobal is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.NotFound($"Promoción global con ID {input.PromocionId.Value} no encontrada.");
            }

            var baseParaGlobal = Math.Max(0.00m, subtotalGeneral - descuentoTiendas);
            var (promoValida, errPromo) = PedidosPromocionesHelper.ValidarPromocionParaUso(
                promoGlobal,
                baseParaGlobal,
                null,
                ahora);

            if (!promoValida)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.BadRequest(errPromo!);
            }

            descuentoGlobal = PedidosPromocionesHelper.CalcularDescuentoPromocion(
                promoGlobal,
                baseParaGlobal,
                costoEnvioGeneral);

            promocionesAIncrementar.Add(promoGlobal.PromocionId);
        }

        foreach (var promoId in promocionesAIncrementar)
        {
            var incrementado = await PedidosPromocionesHelper.TryIncrementarUsoPromocionAsync(
                _context,
                promoId,
                ahora,
                cancellationToken);

            if (!incrementado)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<PedidoResponseDto>.Conflict(
                    $"La promoción {promoId} ya no está vigente o agotó su límite de usos.");
            }
        }

        var descuentoTotal = Math.Round(descuentoTiendas + descuentoGlobal, 2, MidpointRounding.AwayFromZero);
        var totalGeneral = Math.Round(
            Math.Max(0.00m, subtotalGeneral + costoEnvioGeneral - descuentoTotal) + impuestosGeneral,
            2,
            MidpointRounding.AwayFromZero);

        var pedido = new Pedido
        {
            NumeroPedido = numeroPedido,
            UsuarioId = usuarioObjetivoId,
            EstadoId = estadoGlobal.EstadoId,
            PromocionId = input.PromocionId,
            DireccionEnvio = direccionJson,
            Moneda = input.Moneda.Trim().ToUpperInvariant(),
            Subtotal = subtotalGeneral,
            DescuentoTotal = descuentoTotal,
            CostoEnvioTotal = costoEnvioGeneral,
            ImpuestosTotal = impuestosGeneral,
            TotalGeneral = totalGeneral,
            CreadoEn = ahora,
            PedidosEmpresas = subpedidosEntidad
        };

        _context.Pedidos.Add(pedido);
        await _context.SaveChangesAsync(cancellationToken);

        // Registrar movimientos de inventario de tipo RESERVA vinculados al PedidoEmpresaId generado
        var movimientosReserva = reservasPendientesRegistro
            .Select(r => new MovimientoInventario
            {
                InventarioId = r.InventarioId,
                UsuarioId = usuarioActorId,
                TipoMovimiento = "RESERVA",
                Cantidad = r.Cantidad,
                StockAnterior = r.StockAnterior,
                StockNuevo = r.StockNuevo,
                ReferenciaTipo = RefTipoPedidoEmpresa,
                ReferenciaId = r.Subpedido.PedidoEmpresaId,
                Motivo = $"Reserva por pedido {pedido.NumeroPedido} (SKU {r.Sku})",
                CreadoEn = ahora
            })
            .ToList();

        _context.MovimientosInventario.AddRange(movimientosReserva);

        var historialInicial = new List<HistorialPedido>
        {
            new()
            {
                PedidoId = pedido.PedidoId,
                PedidoEmpresaId = null,
                EstadoAnteriorId = null,
                EstadoNuevoId = pedido.EstadoId,
                UsuarioCambioId = usuarioActorId,
                Comentario = string.IsNullOrWhiteSpace(input.ComentarioInicial)
                    ? "Creación inicial del pedido y reserva de stock."
                    : input.ComentarioInicial.Trim(),
                FechaCambio = ahora
            }
        };

        foreach (var sub in pedido.PedidosEmpresas)
        {
            historialInicial.Add(new HistorialPedido
            {
                PedidoId = pedido.PedidoId,
                PedidoEmpresaId = sub.PedidoEmpresaId,
                EstadoAnteriorId = null,
                EstadoNuevoId = sub.EstadoId,
                UsuarioCambioId = usuarioActorId,
                Comentario = $"Creación inicial del sub-pedido para tienda {sub.TiendaId} con stock reservado.",
                FechaCambio = ahora
            });
        }

        _context.HistorialPedidos.AddRange(historialInicial);

        if (carritoExplicito is not null)
        {
            carritoExplicito.Estado = CarritoEstados.CONVERTIDO;
            carritoExplicito.ActualizadoEn = ahora;
        }
        else if (input.ConvertirCarritoActivo)
        {
            var carritoActivo = await _context.Carritos
                .FirstOrDefaultAsync(
                    c => c.UsuarioId == usuarioObjetivoId && c.Estado == CarritoEstados.ACTIVO,
                    cancellationToken);

            if (carritoActivo is not null)
            {
                carritoActivo.Estado = CarritoEstados.CONVERTIDO;
                carritoActivo.ActualizadoEn = ahora;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var creado = await CargarPedidoCompletoAsync(pedido.PedidoId, cancellationToken);
        return WorkflowResult<PedidoResponseDto>.Created(PedidosPromocionesHelper.ToPedidoDto(creado));
    }

    public async Task<WorkflowResult<PedidoResponseDto>> CancelarPedidoAsync(
        long pedidoId,
        long usuarioActorId,
        bool esAdminPlataforma,
        string? motivo,
        CancellationToken cancellationToken)
    {
        var pedido = await _context.Pedidos
            .Include(p => p.Estado)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Estado)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Envios)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId, cancellationToken);

        if (pedido is null)
            return WorkflowResult<PedidoResponseDto>.NotFound($"Pedido con ID {pedidoId} no encontrado.");

        if (!esAdminPlataforma && pedido.UsuarioId != usuarioActorId)
            return WorkflowResult<PedidoResponseDto>.Forbidden("No tienes permiso para cancelar este pedido.");

        if (EsEstadoCancelado(pedido.Estado.Codigo))
            return WorkflowResult<PedidoResponseDto>.Conflict("El pedido ya se encuentra cancelado.");

        var subIds = pedido.PedidosEmpresas.Select(pe => pe.PedidoEmpresaId).ToList();
        var yaDespachadoEnMovimientos = subIds.Count > 0 && await _context.MovimientosInventario
            .AsNoTracking()
            .AnyAsync(
                m => m.ReferenciaTipo == RefTipoPedidoEmpresa
                    && m.ReferenciaId.HasValue
                    && subIds.Contains(m.ReferenciaId.Value)
                    && m.TipoMovimiento == "DESPACHO",
                cancellationToken);

        var algunSubpedidoDespachado = yaDespachadoEnMovimientos
            || pedido.PedidosEmpresas.Any(pe =>
                EsEstadoDespachadoOEntregado(pe.Estado.Codigo)
                || pe.Envios.Any(e => e.EstadoEnvio is "EN_TRANSITO" or "ENTREGADO"));

        if (algunSubpedidoDespachado)
        {
            return WorkflowResult<PedidoResponseDto>.Conflict(
                "No se puede cancelar el pedido porque al menos uno de sus sub-pedidos ya fue despachado o entregado.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var estadoCanceladoGlobal = await ObtenerOAsegurarEstadoAsync(
            CodigosCancelado,
            codigoDefault: "CANCELADO",
            nombreDefault: "Cancelado",
            ambitoRequerido: "GLOBAL",
            ordenDefault: 99,
            cancellationToken);

        var estadoCanceladoSub = estadoCanceladoGlobal.Ambito == "AMBOS"
            ? estadoCanceladoGlobal
            : await ObtenerOAsegurarEstadoAsync(
                CodigosCancelado,
                codigoDefault: "CANCELADO_SUB",
                nombreDefault: "Cancelado",
                ambitoRequerido: "SUBPEDIDO",
                ordenDefault: 99,
                cancellationToken);

        var ahora = DateTime.UtcNow;
        var comentarioFinal = string.IsNullOrWhiteSpace(motivo)
            ? "Pedido cancelado y stock reservado liberado."
            : motivo.Trim();

        foreach (var sub in pedido.PedidosEmpresas)
        {
            if (!EsEstadoCancelado(sub.Estado.Codigo))
            {
                await LiberarReservaSubpedidoEnTransaccionAsync(
                    sub.PedidoEmpresaId,
                    usuarioActorId,
                    $"Liberación por cancelación de pedido {pedido.NumeroPedido}",
                    ahora,
                    cancellationToken);

                var estadoSubAnterior = sub.EstadoId;
                sub.EstadoId = estadoCanceladoSub.EstadoId;

                _context.HistorialPedidos.Add(new HistorialPedido
                {
                    PedidoId = pedido.PedidoId,
                    PedidoEmpresaId = sub.PedidoEmpresaId,
                    EstadoAnteriorId = estadoSubAnterior,
                    EstadoNuevoId = estadoCanceladoSub.EstadoId,
                    UsuarioCambioId = usuarioActorId,
                    Comentario = comentarioFinal,
                    FechaCambio = ahora
                });
            }
        }

        var estadoGlobalAnterior = pedido.EstadoId;
        pedido.EstadoId = estadoCanceladoGlobal.EstadoId;

        _context.HistorialPedidos.Add(new HistorialPedido
        {
            PedidoId = pedido.PedidoId,
            PedidoEmpresaId = null,
            EstadoAnteriorId = estadoGlobalAnterior,
            EstadoNuevoId = estadoCanceladoGlobal.EstadoId,
            UsuarioCambioId = usuarioActorId,
            Comentario = comentarioFinal,
            FechaCambio = ahora
        });

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var actualizado = await CargarPedidoCompletoAsync(pedido.PedidoId, cancellationToken);
        return WorkflowResult<PedidoResponseDto>.Ok(PedidosPromocionesHelper.ToPedidoDto(actualizado));
    }

    public async Task<WorkflowResult<bool>> LiberarReservaPorCancelacionSubpedidoAsync(
        PedidoEmpresa subpedido,
        string codigoEstadoActual,
        long usuarioActorId,
        CancellationToken cancellationToken)
    {
        var yaDespachado = EsEstadoDespachadoOEntregado(codigoEstadoActual)
            || await _context.Envios.AsNoTracking().AnyAsync(
                e => e.PedidoEmpresaId == subpedido.PedidoEmpresaId
                    && (e.EstadoEnvio == "EN_TRANSITO" || e.EstadoEnvio == "ENTREGADO"),
                cancellationToken)
            || await _context.MovimientosInventario.AsNoTracking().AnyAsync(
                m => m.ReferenciaTipo == RefTipoPedidoEmpresa
                    && m.ReferenciaId == subpedido.PedidoEmpresaId
                    && m.TipoMovimiento == "DESPACHO",
                cancellationToken);

        if (yaDespachado)
        {
            return WorkflowResult<bool>.Conflict(
                "No se puede cancelar el sub-pedido porque su mercadería ya fue despachada o entregada.");
        }

        await LiberarReservaSubpedidoEnTransaccionAsync(
            subpedido.PedidoEmpresaId,
            usuarioActorId,
            $"Liberación por cancelación de sub-pedido #{subpedido.PedidoEmpresaId}",
            DateTime.UtcNow,
            cancellationToken);

        return WorkflowResult<bool>.Ok(true);
    }

    public async Task SincronizarPedidoPadreTrasCambioSubpedidoAsync(
        long pedidoId,
        long usuarioActorId,
        DateTime ahoraUtc,
        CancellationToken cancellationToken)
    {
        var pedido = await _context.Pedidos
            .Include(p => p.Estado)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Estado)
            .FirstOrDefaultAsync(p => p.PedidoId == pedidoId, cancellationToken);

        if (pedido is null || pedido.PedidosEmpresas.Count == 0)
            return;

        var todosCancelados = pedido.PedidosEmpresas.All(pe => EsEstadoCancelado(pe.Estado.Codigo));
        if (todosCancelados && !EsEstadoCancelado(pedido.Estado.Codigo))
        {
            var estCancelado = await ObtenerOAsegurarEstadoAsync(
                CodigosCancelado,
                codigoDefault: "CANCELADO",
                nombreDefault: "Cancelado",
                ambitoRequerido: "GLOBAL",
                ordenDefault: 99,
                cancellationToken);

            var anteriorId = pedido.EstadoId;
            pedido.EstadoId = estCancelado.EstadoId;
            _context.HistorialPedidos.Add(new HistorialPedido
            {
                PedidoId = pedido.PedidoId,
                PedidoEmpresaId = null,
                EstadoAnteriorId = anteriorId,
                EstadoNuevoId = estCancelado.EstadoId,
                UsuarioCambioId = usuarioActorId,
                Comentario = "Todos los sub-pedidos fueron cancelados.",
                FechaCambio = ahoraUtc
            });
            return;
        }

        var activos = pedido.PedidosEmpresas
            .Where(pe => !EsEstadoCancelado(pe.Estado.Codigo))
            .ToList();

        if (activos.Count > 0
            && activos.All(pe => pe.Estado.Codigo is "ENTREGADO" or "COMPLETADO")
            && pedido.Estado.Codigo is not ("ENTREGADO" or "COMPLETADO"))
        {
            var estEntregado = await ObtenerOAsegurarEstadoAsync(
                ["ENTREGADO", "COMPLETADO"],
                codigoDefault: "ENTREGADO",
                nombreDefault: "Entregado",
                ambitoRequerido: "GLOBAL",
                ordenDefault: 5,
                cancellationToken);

            var anteriorId = pedido.EstadoId;
            pedido.EstadoId = estEntregado.EstadoId;
            _context.HistorialPedidos.Add(new HistorialPedido
            {
                PedidoId = pedido.PedidoId,
                PedidoEmpresaId = null,
                EstadoAnteriorId = anteriorId,
                EstadoNuevoId = estEntregado.EstadoId,
                UsuarioCambioId = usuarioActorId,
                Comentario = "Todos los sub-pedidos activos fueron entregados.",
                FechaCambio = ahoraUtc
            });
        }
    }

    public async Task<WorkflowResult<Pago>> ActualizarEstadoPagoYSincronizarAsync(
        long pagoId,
        string nuevoEstado,
        string? respuestaPasarela,
        long usuarioActorId,
        CancellationToken cancellationToken)
    {
        var pago = await _context.Pagos
            .FirstOrDefaultAsync(p => p.PagoId == pagoId, cancellationToken);

        if (pago is null)
            return WorkflowResult<Pago>.NotFound("Pago no encontrado.");

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var estadoPagoAnterior = pago.EstadoPago;
        pago.EstadoPago = nuevoEstado;
        pago.RespuestaPasarela = respuestaPasarela;

        if (!string.Equals(estadoPagoAnterior, "CAPTURADO", StringComparison.OrdinalIgnoreCase)
            && string.Equals(nuevoEstado, "CAPTURADO", StringComparison.OrdinalIgnoreCase))
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Estado)
                .Include(p => p.PedidosEmpresas)
                    .ThenInclude(pe => pe.Estado)
                .FirstOrDefaultAsync(p => p.PedidoId == pago.PedidoId, cancellationToken);

            if (pedido is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<Pago>.NotFound("El pedido asociado al pago no existe.");
            }

            if (EsEstadoCancelado(pedido.Estado.Codigo))
            {
                await transaction.RollbackAsync(cancellationToken);
                return WorkflowResult<Pago>.Conflict("No se puede capturar un pago sobre un pedido cancelado.");
            }

            var estadoPagadoGlobal = await ObtenerOAsegurarEstadoAsync(
                ["PAGADO", "CONFIRMADO", "APROBADO"],
                codigoDefault: "PAGADO",
                nombreDefault: "Pagado",
                ambitoRequerido: "GLOBAL",
                ordenDefault: 2,
                cancellationToken);

            var estadoPagadoSub = estadoPagadoGlobal.Ambito == "AMBOS"
                ? estadoPagadoGlobal
                : await ObtenerOAsegurarEstadoAsync(
                    ["PAGADO", "CONFIRMADO", "APROBADO"],
                    codigoDefault: "PAGADO_SUB",
                    nombreDefault: "Pagado",
                    ambitoRequerido: "SUBPEDIDO",
                    ordenDefault: 2,
                    cancellationToken);

            var ahora = DateTime.UtcNow;

            if (pedido.EstadoId != estadoPagadoGlobal.EstadoId
                && !EsEstadoDespachadoOEntregado(pedido.Estado.Codigo))
            {
                var estAnterior = pedido.EstadoId;
                pedido.EstadoId = estadoPagadoGlobal.EstadoId;

                _context.HistorialPedidos.Add(new HistorialPedido
                {
                    PedidoId = pedido.PedidoId,
                    PedidoEmpresaId = null,
                    EstadoAnteriorId = estAnterior,
                    EstadoNuevoId = estadoPagadoGlobal.EstadoId,
                    UsuarioCambioId = usuarioActorId,
                    Comentario = $"Pago #{pago.PagoId} capturado.",
                    FechaCambio = ahora
                });
            }

            foreach (var sub in pedido.PedidosEmpresas)
            {
                if (!EsEstadoCancelado(sub.Estado.Codigo)
                    && !EsEstadoDespachadoOEntregado(sub.Estado.Codigo)
                    && sub.EstadoId != estadoPagadoSub.EstadoId)
                {
                    var estSubAnterior = sub.EstadoId;
                    sub.EstadoId = estadoPagadoSub.EstadoId;

                    _context.HistorialPedidos.Add(new HistorialPedido
                    {
                        PedidoId = pedido.PedidoId,
                        PedidoEmpresaId = sub.PedidoEmpresaId,
                        EstadoAnteriorId = estSubAnterior,
                        EstadoNuevoId = estadoPagadoSub.EstadoId,
                        UsuarioCambioId = usuarioActorId,
                        Comentario = $"Pago #{pago.PagoId} capturado.",
                        FechaCambio = ahora
                    });
                }
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return WorkflowResult<Pago>.Ok(pago);
    }

    public async Task<WorkflowResult<bool>> SincronizarTransicionEnvioEnTransaccionAsync(
        Envio envio,
        string estadoEnvioAnterior,
        string nuevoEstadoEnvio,
        long usuarioActorId,
        bool registrarSeguimientoAutomatico,
        CancellationToken cancellationToken)
    {
        var subpedido = await _context.PedidosEmpresas
            .Include(pe => pe.Estado)
            .FirstOrDefaultAsync(pe => pe.PedidoEmpresaId == envio.PedidoEmpresaId, cancellationToken);

        if (subpedido is null)
            return WorkflowResult<bool>.NotFound("El sub-pedido asociado al envío no existe.");

        if (EsEstadoCancelado(subpedido.Estado.Codigo))
            return WorkflowResult<bool>.Conflict("No se puede despachar ni entregar un envío cuyo sub-pedido está cancelado.");

        var ahora = DateTime.UtcNow;

        if (nuevoEstadoEnvio is "EN_TRANSITO" or "ENTREGADO")
        {
            envio.FechaDespacho ??= ahora;

            if (nuevoEstadoEnvio == "ENTREGADO")
                envio.FechaEntregaReal ??= ahora;

            // Despacho atómico e idempotente del stock reservado (consume StockReservado)
            var despachoOk = await DespacharReservaSubpedidoEnTransaccionAsync(
                subpedido.PedidoEmpresaId,
                usuarioActorId,
                $"Despacho de envío #{envio.EnvioId}",
                ahora,
                cancellationToken);

            if (!despachoOk)
            {
                return WorkflowResult<bool>.Conflict(
                    "Stock reservado insuficiente para completar el despacho de este sub-pedido.");
            }
        }

        if (nuevoEstadoEnvio == "EN_TRANSITO")
        {
            if (subpedido.Estado.Codigo is not ("EN_TRANSITO" or "ENVIADO" or "DESPACHADO" or "ENTREGADO" or "COMPLETADO"))
            {
                var estEnTransitoSub = await ObtenerOAsegurarEstadoAsync(
                    ["EN_TRANSITO", "ENVIADO", "DESPACHADO"],
                    codigoDefault: "EN_TRANSITO",
                    nombreDefault: "En tránsito",
                    ambitoRequerido: "SUBPEDIDO",
                    ordenDefault: 4,
                    cancellationToken);

                var estSubAnt = subpedido.EstadoId;
                subpedido.EstadoId = estEnTransitoSub.EstadoId;
                subpedido.Estado = estEnTransitoSub;

                _context.HistorialPedidos.Add(new HistorialPedido
                {
                    PedidoId = subpedido.PedidoId,
                    PedidoEmpresaId = subpedido.PedidoEmpresaId,
                    EstadoAnteriorId = estSubAnt,
                    EstadoNuevoId = estEnTransitoSub.EstadoId,
                    UsuarioCambioId = usuarioActorId,
                    Comentario = $"Envío #{envio.EnvioId} en tránsito.",
                    FechaCambio = ahora
                });
            }

            var pedidoPadre = await _context.Pedidos
                .Include(p => p.Estado)
                .FirstOrDefaultAsync(p => p.PedidoId == subpedido.PedidoId, cancellationToken);

            if (pedidoPadre is not null
                && !EsEstadoCancelado(pedidoPadre.Estado.Codigo)
                && !EsEstadoDespachadoOEntregado(pedidoPadre.Estado.Codigo))
            {
                var estEnTransitoGlobal = await ObtenerOAsegurarEstadoAsync(
                    ["EN_TRANSITO", "ENVIADO", "DESPACHADO"],
                    codigoDefault: "EN_TRANSITO",
                    nombreDefault: "En tránsito",
                    ambitoRequerido: "GLOBAL",
                    ordenDefault: 4,
                    cancellationToken);

                var estAnt = pedidoPadre.EstadoId;
                pedidoPadre.EstadoId = estEnTransitoGlobal.EstadoId;

                _context.HistorialPedidos.Add(new HistorialPedido
                {
                    PedidoId = pedidoPadre.PedidoId,
                    PedidoEmpresaId = null,
                    EstadoAnteriorId = estAnt,
                    EstadoNuevoId = estEnTransitoGlobal.EstadoId,
                    UsuarioCambioId = usuarioActorId,
                    Comentario = $"Envío #{envio.EnvioId} despachado y en tránsito.",
                    FechaCambio = ahora
                });
            }
        }
        else if (nuevoEstadoEnvio == "ENTREGADO")
        {
            if (subpedido.Estado.Codigo is not ("ENTREGADO" or "COMPLETADO"))
            {
                var estEntregadoSub = await ObtenerOAsegurarEstadoAsync(
                    ["ENTREGADO", "COMPLETADO"],
                    codigoDefault: "ENTREGADO",
                    nombreDefault: "Entregado",
                    ambitoRequerido: "SUBPEDIDO",
                    ordenDefault: 5,
                    cancellationToken);

                var estSubAnt = subpedido.EstadoId;
                subpedido.EstadoId = estEntregadoSub.EstadoId;
                subpedido.Estado = estEntregadoSub;

                _context.HistorialPedidos.Add(new HistorialPedido
                {
                    PedidoId = subpedido.PedidoId,
                    PedidoEmpresaId = subpedido.PedidoEmpresaId,
                    EstadoAnteriorId = estSubAnt,
                    EstadoNuevoId = estEntregadoSub.EstadoId,
                    UsuarioCambioId = usuarioActorId,
                    Comentario = $"Envío #{envio.EnvioId} entregado.",
                    FechaCambio = ahora
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            await SincronizarPedidoPadreTrasCambioSubpedidoAsync(
                subpedido.PedidoId,
                usuarioActorId,
                ahora,
                cancellationToken);
        }

        if (registrarSeguimientoAutomatico
            && !string.Equals(estadoEnvioAnterior, nuevoEstadoEnvio, StringComparison.OrdinalIgnoreCase))
        {
            _context.SeguimientosEnvios.Add(new SeguimientoEnvio
            {
                EnvioId = envio.EnvioId,
                Estado = nuevoEstadoEnvio,
                Ubicacion = null,
                Descripcion = $"Cambio de estado de envío a {nuevoEstadoEnvio}.",
                FechaEvento = ahora
            });
        }

        return WorkflowResult<bool>.Ok(true);
    }

    private sealed record TramoReservaStock(
        long InventarioId,
        long AlmacenId,
        int Cantidad,
        int StockAnterior,
        int StockNuevo);

    private async Task<List<TramoReservaStock>?> ReservarStockAtomicoAsync(
        long empresaId,
        long? sucursalPrincipalId,
        long varianteId,
        long? almacenEspecificoId,
        int cantidadRequerida,
        DateTime ahoraUtc,
        CancellationToken cancellationToken)
    {
        var query = _context.Inventarios
            .AsNoTracking()
            .Where(i => i.VarianteId == varianteId
                && i.Almacen.Activo
                && i.Almacen.EmpresaId == empresaId
                && i.StockDisponible > 0);

        if (almacenEspecificoId.HasValue)
            query = query.Where(i => i.AlmacenId == almacenEspecificoId.Value);

        var candidatos = await query
            .Select(i => new
            {
                i.InventarioId,
                i.AlmacenId,
                i.Almacen.SucursalId,
                i.StockDisponible
            })
            .ToListAsync(cancellationToken);

        var ordenados = candidatos
            .OrderByDescending(i => sucursalPrincipalId.HasValue && i.SucursalId == sucursalPrincipalId.Value)
            .ThenByDescending(i => i.StockDisponible)
            .ThenBy(i => i.InventarioId)
            .ToList();

        var restante = cantidadRequerida;
        var tramos = new List<TramoReservaStock>();

        foreach (var cand in ordenados)
        {
            if (restante <= 0)
                break;

            var tomar = Math.Min(restante, cand.StockDisponible);
            if (tomar <= 0)
                continue;

            var filas = await _context.Inventarios
                .Where(i => i.InventarioId == cand.InventarioId && i.StockDisponible >= tomar)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.StockDisponible, i => i.StockDisponible - tomar)
                    .SetProperty(i => i.StockReservado, i => i.StockReservado + tomar)
                    .SetProperty(i => i.ActualizadoEn, ahoraUtc),
                    cancellationToken);

            if (filas == 0)
                continue;

            var stockNuevo = await _context.Inventarios
                .AsNoTracking()
                .Where(i => i.InventarioId == cand.InventarioId)
                .Select(i => i.StockDisponible)
                .FirstAsync(cancellationToken);

            tramos.Add(new TramoReservaStock(
                cand.InventarioId,
                cand.AlmacenId,
                tomar,
                stockNuevo + tomar,
                stockNuevo));

            restante -= tomar;
        }

        return restante == 0 ? tramos : null;
    }

    private async Task<Dictionary<long, int>> ObtenerReservaAbiertaPorInventarioAsync(
        long pedidoEmpresaId,
        CancellationToken cancellationToken)
    {
        var movimientos = await _context.MovimientosInventario
            .AsNoTracking()
            .Where(m => m.ReferenciaTipo == RefTipoPedidoEmpresa
                && m.ReferenciaId == pedidoEmpresaId
                && (m.TipoMovimiento == "RESERVA"
                    || m.TipoMovimiento == "LIBERACION"
                    || m.TipoMovimiento == "DESPACHO"))
            .Select(m => new { m.InventarioId, m.TipoMovimiento, m.Cantidad })
            .ToListAsync(cancellationToken);

        var resultado = new Dictionary<long, int>();

        foreach (var grupo in movimientos.GroupBy(m => m.InventarioId))
        {
            var reservado = grupo.Where(m => m.TipoMovimiento == "RESERVA").Sum(m => m.Cantidad);
            var liberado = grupo.Where(m => m.TipoMovimiento == "LIBERACION").Sum(m => m.Cantidad);
            var despachado = grupo.Where(m => m.TipoMovimiento == "DESPACHO").Sum(m => m.Cantidad);
            var abierto = reservado - liberado - despachado;

            if (abierto > 0)
                resultado[grupo.Key] = abierto;
        }

        return resultado;
    }

    private async Task<bool> DespacharReservaSubpedidoEnTransaccionAsync(
        long pedidoEmpresaId,
        long usuarioActorId,
        string motivo,
        DateTime ahoraUtc,
        CancellationToken cancellationToken)
    {
        var pendientesPorInventario = await ObtenerReservaAbiertaPorInventarioAsync(
            pedidoEmpresaId,
            cancellationToken);

        if (pendientesPorInventario.Count == 0)
            return true; // Idempotente: ya fue despachado previamente (o no tenía reservas pendientes)

        foreach (var (inventarioId, cantidad) in pendientesPorInventario)
        {
            var filas = await _context.Inventarios
                .Where(i => i.InventarioId == inventarioId && i.StockReservado >= cantidad)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.StockReservado, i => i.StockReservado - cantidad)
                    .SetProperty(i => i.ActualizadoEn, ahoraUtc),
                    cancellationToken);

            if (filas == 0)
                return false;

            var stockDisponibleActual = await _context.Inventarios
                .AsNoTracking()
                .Where(i => i.InventarioId == inventarioId)
                .Select(i => i.StockDisponible)
                .FirstAsync(cancellationToken);

            _context.MovimientosInventario.Add(new MovimientoInventario
            {
                InventarioId = inventarioId,
                UsuarioId = usuarioActorId,
                TipoMovimiento = "DESPACHO",
                Cantidad = cantidad,
                StockAnterior = stockDisponibleActual,
                StockNuevo = stockDisponibleActual,
                ReferenciaTipo = RefTipoPedidoEmpresa,
                ReferenciaId = pedidoEmpresaId,
                Motivo = motivo,
                CreadoEn = ahoraUtc
            });
        }

        return true;
    }

    private async Task LiberarReservaSubpedidoEnTransaccionAsync(
        long pedidoEmpresaId,
        long usuarioActorId,
        string motivo,
        DateTime ahoraUtc,
        CancellationToken cancellationToken)
    {
        var pendientesPorInventario = await ObtenerReservaAbiertaPorInventarioAsync(
            pedidoEmpresaId,
            cancellationToken);

        if (pendientesPorInventario.Count == 0)
            return;

        foreach (var (inventarioId, cantidad) in pendientesPorInventario)
        {
            var filas = await _context.Inventarios
                .Where(i => i.InventarioId == inventarioId && i.StockReservado >= cantidad)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(i => i.StockDisponible, i => i.StockDisponible + cantidad)
                    .SetProperty(i => i.StockReservado, i => i.StockReservado - cantidad)
                    .SetProperty(i => i.ActualizadoEn, ahoraUtc),
                    cancellationToken);

            if (filas == 0)
                continue;

            var stockNuevo = await _context.Inventarios
                .AsNoTracking()
                .Where(i => i.InventarioId == inventarioId)
                .Select(i => i.StockDisponible)
                .FirstAsync(cancellationToken);

            _context.MovimientosInventario.Add(new MovimientoInventario
            {
                InventarioId = inventarioId,
                UsuarioId = usuarioActorId,
                TipoMovimiento = "LIBERACION",
                Cantidad = cantidad,
                StockAnterior = stockNuevo - cantidad,
                StockNuevo = stockNuevo,
                ReferenciaTipo = RefTipoPedidoEmpresa,
                ReferenciaId = pedidoEmpresaId,
                Motivo = motivo,
                CreadoEn = ahoraUtc
            });
        }
    }

    private async Task<(bool Valida, string? Error, string? DireccionJson)> ResolverDireccionEnvioJsonAsync(
        long usuarioId,
        long? direccionId,
        string? direccionEnvioJson,
        CancellationToken cancellationToken)
    {
        if (direccionId.HasValue)
        {
            var direccion = await _context.Direcciones
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    d => d.DireccionId == direccionId.Value
                        && (d.UsuarioId == null || d.UsuarioId == usuarioId),
                    cancellationToken);

            if (direccion is null)
                return (false, $"Dirección con ID {direccionId.Value} no encontrada para este usuario.", null);

            var snapshot = JsonSerializer.Serialize(new
            {
                direccion_id = direccion.DireccionId,
                alias = direccion.Alias,
                pais_iso = direccion.PaisIso,
                departamento_estado = direccion.DepartamentoEstado,
                ciudad = direccion.Ciudad,
                codigo_postal = direccion.CodigoPostal,
                linea_direccion_1 = direccion.LineaDireccion1,
                linea_direccion_2 = direccion.LineaDireccion2,
                referencia = direccion.Referencia,
                latitud = direccion.Latitud,
                longitud = direccion.Longitud
            });

            return (true, null, snapshot);
        }

        if (string.IsNullOrWhiteSpace(direccionEnvioJson))
            return (false, "Debe proporcionar DireccionId o un objeto JSON válido en DireccionEnvio.", null);

        try
        {
            using var _ = JsonDocument.Parse(direccionEnvioJson);
            return (true, null, direccionEnvioJson.Trim());
        }
        catch (JsonException)
        {
            return (false, "DireccionEnvio debe ser un JSON válido.", null);
        }
    }

    private async Task<EstadoPedido> ObtenerOAsegurarEstadoAsync(
        IReadOnlyList<string> codigosCandidatos,
        string codigoDefault,
        string nombreDefault,
        string ambitoRequerido,
        short ordenDefault,
        CancellationToken cancellationToken)
    {
        var estadosCompatibles = await _context.EstadosPedidos
            .AsNoTracking()
            .Where(e => codigosCandidatos.Contains(e.Codigo)
                && (e.Ambito == ambitoRequerido || e.Ambito == "AMBOS"))
            .ToListAsync(cancellationToken);

        foreach (var cod in codigosCandidatos)
        {
            var match = estadosCompatibles
                .FirstOrDefault(e => string.Equals(e.Codigo, cod, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
                return match;
        }

        // Si el código default ya existe pero con otro ámbito incompatible, usamos sufijo; si no existe, lo creamos con AMBOS
        var codigoFinal = await _context.EstadosPedidos.AnyAsync(e => e.Codigo == codigoDefault, cancellationToken)
            ? $"{codigoDefault}_{ambitoRequerido}"
            : codigoDefault;

        var existenteAlterno = await _context.EstadosPedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Codigo == codigoFinal, cancellationToken);

        if (existenteAlterno is not null)
            return existenteAlterno;

        var nuevo = new EstadoPedido
        {
            Codigo = codigoFinal,
            Nombre = nombreDefault,
            Ambito = "AMBOS",
            OrdenSecuencia = ordenDefault
        };

        _context.EstadosPedidos.Add(nuevo);
        await _context.SaveChangesAsync(cancellationToken);
        _context.Entry(nuevo).State = EntityState.Detached;

        return nuevo;
    }

    private Task<Pedido> CargarPedidoCompletoAsync(long pedidoId, CancellationToken cancellationToken) =>
        _context.Pedidos
            .AsNoTracking()
            .Include(p => p.Estado)
            .Include(p => p.Promocion)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Estado)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Tienda)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.PromocionTienda)
            .Include(p => p.PedidosEmpresas)
                .ThenInclude(pe => pe.Detalles)
            .Include(p => p.HistorialPedidos)
                .ThenInclude(h => h.EstadoAnterior)
            .Include(p => p.HistorialPedidos)
                .ThenInclude(h => h.EstadoNuevo)
            .AsSplitQuery()
            .FirstAsync(p => p.PedidoId == pedidoId, cancellationToken);

    public static bool EsEstadoCancelado(string? codigo) =>
        !string.IsNullOrWhiteSpace(codigo)
        && CodigosCancelado.Contains(codigo.Trim().ToUpperInvariant());

    public static bool EsEstadoDespachadoOEntregado(string? codigo) =>
        !string.IsNullOrWhiteSpace(codigo)
        && CodigosDespachadoOEntregado.Contains(codigo.Trim().ToUpperInvariant());
}
