using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.PedidosPromociones.DTOs;

public class CrearPedidoRequestDto
{
    [MaxLength(30)]
    public string? NumeroPedido { get; set; }

    public long UsuarioId { get; set; }
    public short EstadoId { get; set; }
    public long? PromocionId { get; set; }

    public long? DireccionId { get; set; }

    public string DireccionEnvio { get; set; } = "{}";

    [Required]
    [MaxLength(3)]
    public string Moneda { get; set; } = "USD";

    public string? ComentarioInicial { get; set; }

    public bool ConvertirCarritoActivo { get; set; } = false;

    [Required]
    [MinLength(1)]
    public List<CrearSubpedidoItemDto> Subpedidos { get; set; } = [];
}

public class CheckoutCarritoRequestDto
{
    public long? DireccionId { get; set; }

    public string? DireccionEnvio { get; set; }

    [MaxLength(3)]
    public string Moneda { get; set; } = "USD";

    public long? PromocionId { get; set; }

    [MaxLength(40)]
    public string? CodigoCuponGlobal { get; set; }

    [MaxLength(500)]
    public string? ComentarioInicial { get; set; }

    public List<CheckoutTiendaOpcionDto> OpcionesPorTienda { get; set; } = [];
}

public class CheckoutTiendaOpcionDto
{
    public long TiendaId { get; set; }
    public decimal CostoEnvio { get; set; } = 0.00m;
    public long? PromocionTiendaId { get; set; }

    [MaxLength(40)]
    public string? CodigoCuponTienda { get; set; }
}

public class CancelarPedidoDto
{
    [MaxLength(500)]
    public string? Motivo { get; set; }
}

public class CrearSubpedidoItemDto
{
    public long TiendaId { get; set; }
    public short? EstadoId { get; set; }
    public long? PromocionTiendaId { get; set; }
    public decimal CostoEnvio { get; set; } = 0.00m;
    public decimal PorcentajeComisionAplicado { get; set; } = 10.00m;

    [Required]
    [MinLength(1)]
    public List<CrearDetalleItemDto> Detalles { get; set; } = [];
}

public class CrearSubpedidoIndividualDto
{
    public long PedidoId { get; set; }
    public long TiendaId { get; set; }
    public short EstadoId { get; set; }
    public long? PromocionTiendaId { get; set; }
    public decimal CostoEnvio { get; set; } = 0.00m;
    public decimal PorcentajeComisionAplicado { get; set; } = 10.00m;
    public long? UsuarioCambioId { get; set; }
    public string? Comentario { get; set; }

    [Required]
    [MinLength(1)]
    public List<CrearDetalleItemDto> Detalles { get; set; } = [];
}

public class CrearDetalleItemDto
{
    public long VarianteId { get; set; }
    public long? AlmacenId { get; set; }

    // Ignorados en checkout/creación: el servidor toma nombre, SKU y precio reales de ProductoVariante.
    [MaxLength(200)]
    public string? NombreProducto { get; set; }

    [MaxLength(60)]
    public string? Sku { get; set; }

    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal DescuentoLinea { get; set; } = 0.00m;
    public decimal ImpuestoLinea { get; set; } = 0.00m;
}

public class CrearDetalleIndividualDto : CrearDetalleItemDto
{
    public long PedidoEmpresaId { get; set; }
}

public class ActualizarEstadoPedidoDto
{
    public short EstadoNuevoId { get; set; }
    public long? UsuarioCambioId { get; set; }

    [MaxLength(500)]
    public string? Comentario { get; set; }
}

public class RegistrarHistorialDto
{
    public long PedidoId { get; set; }
    public long? PedidoEmpresaId { get; set; }
    public short? EstadoAnteriorId { get; set; }
    public short EstadoNuevoId { get; set; }
    public long? UsuarioCambioId { get; set; }

    [MaxLength(500)]
    public string? Comentario { get; set; }
}

public class PedidoDetalleResponseDto
{
    public long PedidoDetalleId { get; set; }
    public long PedidoEmpresaId { get; set; }
    public long VarianteId { get; set; }
    public long? AlmacenId { get; set; }
    public string NombreProducto { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal DescuentoLinea { get; set; }
    public decimal ImpuestoLinea { get; set; }
    public decimal SubtotalLinea { get; set; }
}

public class HistorialPedidoResponseDto
{
    public long HistorialId { get; set; }
    public long PedidoId { get; set; }
    public long? PedidoEmpresaId { get; set; }
    public short? EstadoAnteriorId { get; set; }
    public string? EstadoAnteriorCodigo { get; set; }
    public string? EstadoAnteriorNombre { get; set; }
    public short EstadoNuevoId { get; set; }
    public string EstadoNuevoCodigo { get; set; } = string.Empty;
    public string EstadoNuevoNombre { get; set; } = string.Empty;
    public long? UsuarioCambioId { get; set; }
    public string? Comentario { get; set; }
    public DateTime FechaCambio { get; set; }
}

public class PedidoEmpresaResponseDto
{
    public long PedidoEmpresaId { get; set; }
    public long PedidoId { get; set; }
    public long TiendaId { get; set; }
    public string? TiendaNombre { get; set; }
    public string? TiendaSlug { get; set; }
    public short EstadoId { get; set; }
    public string EstadoCodigo { get; set; } = string.Empty;
    public string EstadoNombre { get; set; } = string.Empty;
    public long? PromocionTiendaId { get; set; }
    public string? PromocionTiendaCodigo { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; }
    public decimal CostoEnvio { get; set; }
    public decimal Impuestos { get; set; }
    public decimal TotalSubpedido { get; set; }
    public decimal PorcentajeComisionAplicado { get; set; }
    public decimal MontoComision { get; set; }
    public decimal MontoNetoEmpresa { get; set; }
    public DateTime CreadoEn { get; set; }
    public List<PedidoDetalleResponseDto> Detalles { get; set; } = [];
    public List<HistorialPedidoResponseDto> Historial { get; set; } = [];
}

public class PedidoResponseDto
{
    public long PedidoId { get; set; }
    public string NumeroPedido { get; set; } = string.Empty;
    public long UsuarioId { get; set; }
    public short EstadoId { get; set; }
    public string EstadoCodigo { get; set; } = string.Empty;
    public string EstadoNombre { get; set; } = string.Empty;
    public long? PromocionId { get; set; }
    public string? PromocionCodigo { get; set; }
    public string DireccionEnvio { get; set; } = "{}";
    public string Moneda { get; set; } = "USD";
    public decimal Subtotal { get; set; }
    public decimal DescuentoTotal { get; set; }
    public decimal CostoEnvioTotal { get; set; }
    public decimal ImpuestosTotal { get; set; }
    public decimal TotalGeneral { get; set; }
    public DateTime CreadoEn { get; set; }
    public List<PedidoEmpresaResponseDto> Subpedidos { get; set; } = [];
    public List<HistorialPedidoResponseDto> Historial { get; set; } = [];
}
