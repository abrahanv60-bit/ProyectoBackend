using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.InventarioCompra.DTOs;

public class AgregarDeseoDto
{
    [Range(1, long.MaxValue)]
    public long VarianteId { get; set; }
}

public record ListaDeseoResponseDto(long ListaDeseoId, long VarianteId, DateTime CreadoEn);