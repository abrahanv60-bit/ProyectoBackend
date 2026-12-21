using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.InventarioCompra.DTOs;

public class CrearInventarioDto
{
    [Range(1, long.MaxValue)]
    public long AlmacenId { get; set; }

    [Range(1, long.MaxValue)]
    public long VarianteId { get; set; }

    [Range(0, int.MaxValue)]
    public int StockMinimo { get; set; }
}

public class ActualizarInventarioDto
{
    [Range(0, int.MaxValue)]
    public int StockMinimo { get; set; }
}

public record InventarioResponseDto(
    long InventarioId,
    long AlmacenId,
    long VarianteId,
    int StockDisponible,
    int StockReservado,
    int StockMinimo,
    DateTime ActualizadoEn);

public record DisponibilidadVarianteResponseDto(
    long VarianteId,
    long ProductoId,
    string Sku,
    bool Disponible,
    int StockDisponible);
