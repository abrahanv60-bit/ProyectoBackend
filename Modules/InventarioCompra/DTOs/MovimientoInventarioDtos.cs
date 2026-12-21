using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.InventarioCompra.DTOs;

public class CrearMovimientoDto
{
    [Range(1, long.MaxValue)]
    public long InventarioId { get; set; }

    [Required]
    [RegularExpression("^(ENTRADA|SALIDA|RESERVA|LIBERACION|DESPACHO|AJUSTE|DEVOLUCION)$",
        ErrorMessage = "Tipo de movimiento inválido.")]
    public string TipoMovimiento { get; set; } = string.Empty;

    // Positiva en todos los tipos; solo AJUSTE admite negativos.
    public int Cantidad { get; set; }

    [MaxLength(30)]
    public string? ReferenciaTipo { get; set; }

    public long? ReferenciaId { get; set; }

    [MaxLength(255)]
    public string? Motivo { get; set; }
}

public record MovimientoResponseDto(
    long MovimientoId,
    long InventarioId,
    long? UsuarioId,
    string TipoMovimiento,
    int Cantidad,
    int StockAnterior,
    int StockNuevo,
    string? ReferenciaTipo,
    long? ReferenciaId,
    string? Motivo,
    DateTime CreadoEn);