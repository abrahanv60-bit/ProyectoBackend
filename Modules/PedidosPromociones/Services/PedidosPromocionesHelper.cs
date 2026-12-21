using Backend.Data;
using Backend.Modules.PedidosPromociones.DTOs;
using Backend.Modules.PedidosPromociones.Entities;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PedidosPromociones.Services;

internal static class PedidosPromocionesHelper
{
    public static (bool Valida, string? MensajeError) ValidarPromocionParaUso(
        Promocion promo,
        decimal montoBase,
        long? tiendaIdObjetivo,
        DateTime ahoraUtc)
    {
        if (!promo.Activa)
            return (false, $"La promoción '{promo.Nombre}' está desactivada.");

        if (ahoraUtc < promo.FechaInicio || ahoraUtc > promo.FechaFin)
            return (false, $"La promoción '{promo.Nombre}' no se encuentra vigente.");

        if (promo.UsosMaximos.HasValue && promo.UsosActuales >= promo.UsosMaximos.Value)
            return (false, $"La promoción '{promo.Nombre}' alcanzó su límite máximo de usos.");

        if (tiendaIdObjetivo.HasValue)
        {
            if (promo.TiendaId.HasValue && promo.TiendaId.Value != tiendaIdObjetivo.Value)
                return (false, $"La promoción '{promo.Nombre}' pertenece a otra tienda y no puede aplicarse a la tienda {tiendaIdObjetivo.Value}.");
        }
        else if (promo.TiendaId.HasValue)
        {
            return (false, $"La promoción '{promo.Nombre}' es exclusiva de la tienda {promo.TiendaId.Value} y no puede aplicarse como promoción global.");
        }

        if (promo.MontoMinimoCompra.HasValue && montoBase < promo.MontoMinimoCompra.Value)
            return (false, $"El monto mínimo de compra para '{promo.Nombre}' es {promo.MontoMinimoCompra.Value:0.00}.");

        return (true, null);
    }

    public static decimal CalcularDescuentoPromocion(Promocion promo, decimal subtotal, decimal costoEnvio)
    {
        var descuento = promo.TipoDescuento switch
        {
            "PORCENTAJE" => Math.Round(subtotal * (promo.ValorDescuento / 100m), 2, MidpointRounding.AwayFromZero),
            "MONTO_FIJO" => promo.ValorDescuento,
            "ENVIO_GRATIS" => costoEnvio,
            _ => 0.00m
        };

        var tope = promo.TipoDescuento == "ENVIO_GRATIS" ? costoEnvio : subtotal;
        return Math.Clamp(descuento, 0.00m, Math.Max(0.00m, tope));
    }

    public static (bool Valido, string? MensajeError, PedidoDetalle? Detalle) ConstruirDetalle(CrearDetalleItemDto item)
    {
        if (string.IsNullOrWhiteSpace(item.NombreProducto))
            return (false, "El nombre del producto es obligatorio.", null);

        if (string.IsNullOrWhiteSpace(item.Sku))
            return (false, "El SKU del producto es obligatorio.", null);

        if (item.Cantidad <= 0)
            return (false, $"La cantidad para SKU '{item.Sku}' debe ser mayor que cero.", null);

        if (item.PrecioUnitario < 0)
            return (false, $"El precio unitario para SKU '{item.Sku}' no puede ser negativo.", null);

        if (item.DescuentoLinea < 0 || item.ImpuestoLinea < 0)
            return (false, $"Los descuentos e impuestos de línea para SKU '{item.Sku}' no pueden ser negativos.", null);

        var bruto = Math.Round(item.Cantidad * item.PrecioUnitario, 2, MidpointRounding.AwayFromZero);
        if (item.DescuentoLinea > bruto)
            return (false, $"El descuento de línea para SKU '{item.Sku}' no puede superar el importe bruto.", null);

        var subtotalLinea = Math.Round(bruto - item.DescuentoLinea, 2, MidpointRounding.AwayFromZero);

        var detalle = new PedidoDetalle
        {
            VarianteId = item.VarianteId,
            AlmacenId = item.AlmacenId,
            NombreProducto = item.NombreProducto.Trim(),
            Sku = item.Sku.Trim(),
            Cantidad = item.Cantidad,
            PrecioUnitario = item.PrecioUnitario,
            DescuentoLinea = item.DescuentoLinea,
            ImpuestoLinea = item.ImpuestoLinea,
            SubtotalLinea = subtotalLinea
        };

        return (true, null, detalle);
    }

    public static void RecalcularMontosSubpedido(PedidoEmpresa subpedido)
    {
        subpedido.Subtotal = subpedido.Detalles.Sum(d => d.SubtotalLinea);
        subpedido.Impuestos = subpedido.Detalles.Sum(d => d.ImpuestoLinea);

        var baseConEnvio = Math.Max(0.00m, subpedido.Subtotal - subpedido.Descuento) + subpedido.CostoEnvio;
        subpedido.TotalSubpedido = Math.Round(baseConEnvio + subpedido.Impuestos, 2, MidpointRounding.AwayFromZero);

        var baseComision = Math.Max(0.00m, subpedido.Subtotal - subpedido.Descuento);
        subpedido.MontoComision = Math.Round(baseComision * (subpedido.PorcentajeComisionAplicado / 100m), 2, MidpointRounding.AwayFromZero);
        subpedido.MontoNetoEmpresa = Math.Round(subpedido.TotalSubpedido - subpedido.MontoComision, 2, MidpointRounding.AwayFromZero);
    }

    public static async Task<bool> TryIncrementarUsoPromocionAsync(
        AppDbContext context,
        long promocionId,
        DateTime ahoraUtc,
        CancellationToken cancellationToken)
    {
        var filasAfectadas = await context.Promociones
            .Where(p => p.PromocionId == promocionId
                && p.Activa
                && p.FechaInicio <= ahoraUtc
                && p.FechaFin >= ahoraUtc
                && (!p.UsosMaximos.HasValue || p.UsosActuales < p.UsosMaximos.Value))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(p => p.UsosActuales, p => p.UsosActuales + 1),
                cancellationToken);

        return filasAfectadas == 1;
    }

    public static EstadoPedidoResponseDto ToEstadoDto(EstadoPedido e) => new()
    {
        EstadoId = e.EstadoId,
        Codigo = e.Codigo,
        Nombre = e.Nombre,
        Ambito = e.Ambito,
        OrdenSecuencia = e.OrdenSecuencia
    };

    public static PromocionResponseDto ToPromocionDto(Promocion p, DateTime ahoraUtc) => new()
    {
        PromocionId = p.PromocionId,
        TiendaId = p.TiendaId,
        TiendaNombre = p.Tienda?.NombreTienda,
        Nombre = p.Nombre,
        CodigoCupon = p.CodigoCupon,
        TipoDescuento = p.TipoDescuento,
        ValorDescuento = p.ValorDescuento,
        MontoMinimoCompra = p.MontoMinimoCompra,
        FechaInicio = p.FechaInicio,
        FechaFin = p.FechaFin,
        UsosMaximos = p.UsosMaximos,
        UsosActuales = p.UsosActuales,
        Activa = p.Activa,
        Vigente = p.Activa
            && p.FechaInicio <= ahoraUtc
            && p.FechaFin >= ahoraUtc
            && (!p.UsosMaximos.HasValue || p.UsosActuales < p.UsosMaximos.Value)
    };

    public static PedidoDetalleResponseDto ToDetalleDto(PedidoDetalle d) => new()
    {
        PedidoDetalleId = d.PedidoDetalleId,
        PedidoEmpresaId = d.PedidoEmpresaId,
        VarianteId = d.VarianteId,
        AlmacenId = d.AlmacenId,
        NombreProducto = d.NombreProducto,
        Sku = d.Sku,
        Cantidad = d.Cantidad,
        PrecioUnitario = d.PrecioUnitario,
        DescuentoLinea = d.DescuentoLinea,
        ImpuestoLinea = d.ImpuestoLinea,
        SubtotalLinea = d.SubtotalLinea
    };

    public static HistorialPedidoResponseDto ToHistorialDto(HistorialPedido h) => new()
    {
        HistorialId = h.HistorialId,
        PedidoId = h.PedidoId,
        PedidoEmpresaId = h.PedidoEmpresaId,
        EstadoAnteriorId = h.EstadoAnteriorId,
        EstadoAnteriorCodigo = h.EstadoAnterior?.Codigo,
        EstadoAnteriorNombre = h.EstadoAnterior?.Nombre,
        EstadoNuevoId = h.EstadoNuevoId,
        EstadoNuevoCodigo = h.EstadoNuevo?.Codigo ?? string.Empty,
        EstadoNuevoNombre = h.EstadoNuevo?.Nombre ?? string.Empty,
        UsuarioCambioId = h.UsuarioCambioId,
        Comentario = h.Comentario,
        FechaCambio = h.FechaCambio
    };

    public static PedidoEmpresaResponseDto ToSubpedidoDto(PedidoEmpresa pe) => new()
    {
        PedidoEmpresaId = pe.PedidoEmpresaId,
        PedidoId = pe.PedidoId,
        TiendaId = pe.TiendaId,
        TiendaNombre = pe.Tienda?.NombreTienda,
        TiendaSlug = pe.Tienda?.Slug,
        EstadoId = pe.EstadoId,
        EstadoCodigo = pe.Estado?.Codigo ?? string.Empty,
        EstadoNombre = pe.Estado?.Nombre ?? string.Empty,
        PromocionTiendaId = pe.PromocionTiendaId,
        PromocionTiendaCodigo = pe.PromocionTienda?.CodigoCupon,
        Subtotal = pe.Subtotal,
        Descuento = pe.Descuento,
        CostoEnvio = pe.CostoEnvio,
        Impuestos = pe.Impuestos,
        TotalSubpedido = pe.TotalSubpedido,
        PorcentajeComisionAplicado = pe.PorcentajeComisionAplicado,
        MontoComision = pe.MontoComision,
        MontoNetoEmpresa = pe.MontoNetoEmpresa,
        CreadoEn = pe.CreadoEn,
        Detalles = pe.Detalles
            .OrderBy(d => d.PedidoDetalleId)
            .Select(ToDetalleDto)
            .ToList(),
        Historial = pe.HistorialPedidos
            .OrderBy(h => h.FechaCambio)
            .ThenBy(h => h.HistorialId)
            .Select(ToHistorialDto)
            .ToList()
    };

    public static PedidoResponseDto ToPedidoDto(Pedido p) => new()
    {
        PedidoId = p.PedidoId,
        NumeroPedido = p.NumeroPedido,
        UsuarioId = p.UsuarioId,
        EstadoId = p.EstadoId,
        EstadoCodigo = p.Estado?.Codigo ?? string.Empty,
        EstadoNombre = p.Estado?.Nombre ?? string.Empty,
        PromocionId = p.PromocionId,
        PromocionCodigo = p.Promocion?.CodigoCupon,
        DireccionEnvio = p.DireccionEnvio,
        Moneda = p.Moneda,
        Subtotal = p.Subtotal,
        DescuentoTotal = p.DescuentoTotal,
        CostoEnvioTotal = p.CostoEnvioTotal,
        ImpuestosTotal = p.ImpuestosTotal,
        TotalGeneral = p.TotalGeneral,
        CreadoEn = p.CreadoEn,
        Subpedidos = p.PedidosEmpresas
            .OrderBy(pe => pe.PedidoEmpresaId)
            .Select(ToSubpedidoDto)
            .ToList(),
        Historial = p.HistorialPedidos
            .OrderBy(h => h.FechaCambio)
            .ThenBy(h => h.HistorialId)
            .Select(ToHistorialDto)
            .ToList()
    };
}
