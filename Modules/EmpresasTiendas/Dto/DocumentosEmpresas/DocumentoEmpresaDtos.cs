using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.EmpresasTiendas.DTOs.DocumentosEmpresas;

public class DocumentoEmpresaCreateDto
{
    [Required]
    [RegularExpression("REGISTRO_FISCAL|ACTA_CONSTITUTIVA|IDENTIDAD_REP|CUENTA_BANCARIA")]
    public string TipoDocumento { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string UrlArchivo { get; set; } = string.Empty;
}

public class DocumentoEmpresaRevisionDto
{
    [Required]
    [RegularExpression("PENDIENTE|APROBADO|RECHAZADO")]
    public string EstadoRevision { get; set; } = string.Empty;

    public string? Observaciones { get; set; }
}

public class DocumentoEmpresaResponseDto
{
    public long DocumentoId { get; set; }
    public long EmpresaId { get; set; }
    public string TipoDocumento { get; set; } = string.Empty;
    public string UrlArchivo { get; set; } = string.Empty;
    public string EstadoRevision { get; set; } = string.Empty;
    public string? Observaciones { get; set; }
    public long? RevisadoPor { get; set; }
    public DateTime SubidoEn { get; set; }
}
