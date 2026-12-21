using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.PedidosPromociones.DTOs;

public class EstadoPedidoRequestDto
{
    [Required]
    [MaxLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [MaxLength(60)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Ambito { get; set; } = string.Empty;

    public short OrdenSecuencia { get; set; }
}

public class EstadoPedidoResponseDto
{
    public short EstadoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Ambito { get; set; } = string.Empty;
    public short OrdenSecuencia { get; set; }
}

public class PromocionRequestDto
{
    public long? TiendaId { get; set; }

    [Required]
    [MaxLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(40)]
    public string? CodigoCupon { get; set; }

    [Required]
    [MaxLength(20)]
    public string TipoDescuento { get; set; } = string.Empty;

    public decimal ValorDescuento { get; set; }
    public decimal? MontoMinimoCompra { get; set; } = 0.00m;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public int? UsosMaximos { get; set; }
    public bool Activa { get; set; } = true;
}

public class PromocionResponseDto
{
    public long PromocionId { get; set; }
    public long? TiendaId { get; set; }
    public string? TiendaNombre { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? CodigoCupon { get; set; }
    public string TipoDescuento { get; set; } = string.Empty;
    public decimal ValorDescuento { get; set; }
    public decimal? MontoMinimoCompra { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public int? UsosMaximos { get; set; }
    public int UsosActuales { get; set; }
    public bool Activa { get; set; }
    public bool Vigente { get; set; }
}

public class ValidarCuponRequestDto
{
    [Required]
    [MaxLength(40)]
    public string CodigoCupon { get; set; } = string.Empty;

    public decimal SubtotalCompra { get; set; }
    public decimal CostoEnvio { get; set; } = 0.00m;
    public long? TiendaId { get; set; }
}

public class ValidarCuponResponseDto
{
    public bool Valido { get; set; }
    public long PromocionId { get; set; }
    public long? TiendaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? CodigoCupon { get; set; }
    public string TipoDescuento { get; set; } = string.Empty;
    public decimal ValorDescuento { get; set; }
    public decimal DescuentoCalculado { get; set; }
}
