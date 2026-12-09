using System;

namespace Backend.Models;

public class DocumentoEmpresa
{
    public long DocumentoId { get; set; }

    public long EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;

    // CK: tipo_documento IN ('REGISTRO_FISCAL','ACTA_CONSTITUTIVA','IDENTIDAD_REP','CUENTA_BANCARIA')
    public string TipoDocumento { get; set; } = null!;

    public string UrlArchivo { get; set; } = null!;

    // CK: estado_revision IN ('PENDIENTE','APROBADO','RECHAZADO')
    public string EstadoRevision { get; set; } = "PENDIENTE";

    public string? Observaciones { get; set; }

    public long? RevisadoPor { get; set; }
    public Usuario? Revisor { get; set; }

    public DateTime SubidoEn { get; set; } = DateTime.UtcNow;
}
