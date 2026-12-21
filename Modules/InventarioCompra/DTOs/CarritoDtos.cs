using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.InventarioCompra.DTOs;

public class AgregarDetalleCarritoDto
{
    [Range(1, long.MaxValue)]
    public long VarianteId { get; set; }

    [Range(1, 10000)]
    public int Cantidad { get; set; }
}

public class ActualizarDetalleCarritoDto
{
    [Range(1, 10000)]
    public int Cantidad { get; set; }
}

public class FusionarCarritoDto
{
    [MaxLength(120)]
    public string? TokenSesion { get; set; }
}

public record CarritoDetalleResponseDto(
    long CarritoDetalleId,
    long VarianteId,
    long ProductoId,
    string NombreProducto,
    string ProductoSlug,
    string Sku,
    decimal PrecioUnitario,
    decimal? PrecioComparacion,
    string? ImagenUrl,
    long TiendaId,
    string NombreTienda,
    string TiendaSlug,
    int Cantidad,
    decimal SubtotalLinea,
    int StockDisponible,
    bool Disponible,
    DateTime AgregadoEn);

public record CarritoResponseDto(
    long CarritoId,
    long? UsuarioId,
    string? TokenSesion,
    string Estado,
    int TotalItems,
    decimal Subtotal,
    DateTime CreadoEn,
    DateTime ActualizadoEn,
    List<CarritoDetalleResponseDto> Detalles);
