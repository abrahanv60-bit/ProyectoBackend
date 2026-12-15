namespace Backend.Modules.EmpresasTiendas.Entities;

public class Empresa
{
    public long EmpresaId { get; set; }
    public string RazonSocial { get; set; } = string.Empty;
    public string NombreComercial { get; set; } = string.Empty;
    public string IdentificacionFiscal { get; set; } = string.Empty;
    public string EmailCorporativo { get; set; } = string.Empty;
    public string? TelefonoCorporativo { get; set; }
    public string EstadoVerificacion { get; set; } = "PENDIENTE";
    public decimal TasaComisionBase { get; set; } = 10.00m;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<Tienda> Tienda { get; set; } = [];
    public ICollection<EmpresaUsuario> EmpresasUsuarios { get; set; } = [];
    public ICollection<DocumentoEmpresa> DocumentosEmpresas { get; set; } = [];
    public ICollection<Sucursal> Sucursales { get; set; } = [];
    public ICollection<Almacen> Almacenes { get; set; } = [];
}