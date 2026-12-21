using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.InventarioCompra.DTOs;

public class AgregarDeseoDto
{
    [Range(1, long.MaxValue)]
    public long VarianteId { get; set; }
}

public record ListaDeseoResponseDto(
    long ListaDeseoId,
    long VarianteId,
    long ProductoId,
    string NombreProducto,
    string ProductoSlug,
    string Sku,
    decimal Precio,
    decimal? PrecioComparacion,
    string? ImagenUrl,
    long TiendaId,
    string NombreTienda,
    string TiendaSlug,
    int StockDisponible,
    bool Disponible,
    DateTime CreadoEn);
