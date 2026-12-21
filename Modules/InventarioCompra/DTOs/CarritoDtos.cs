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

public record CarritoDetalleResponseDto(
    long CarritoDetalleId,
    long VarianteId,
    int Cantidad,
    DateTime AgregadoEn);

public record CarritoResponseDto(
    long CarritoId,
    long? UsuarioId,
    string? TokenSesion,
    string Estado,
    DateTime CreadoEn,
    DateTime ActualizadoEn,
    List<CarritoDetalleResponseDto> Detalles);