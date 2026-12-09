using System;

namespace Backend.Models;

public class Empresa
{
    public long EmpresaId { get; set; }
    public string RazonSocial { get; set; } = null!;
    public string NombreComercial { get; set; } = null!;
    public string IdentificacionFiscal { get; set; } = null!; // RUC/NIT/RFC/CIF, UQ
    public string EmailCorporativo { get; set; } = null!;
    public string? TelefonoCorporativo { get; set; }

    // CK: estado_verificacion IN ('PENDIENTE','VERIFICADA','RECHAZADA','BLOQUEADA')
    public string EstadoVerificacion { get; set; } = "PENDIENTE";

    // CK: 0 <= tasa_comision_base <= 100
    public decimal TasaComisionBase { get; set; } = 10.00m;

    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    // Navegación (dentro de tu módulo)
    public ICollection<EmpresaUsuario> EmpresasUsuarios { get; set; } = new List<EmpresaUsuario>();
    public ICollection<DocumentoEmpresa> DocumentosEmpresas { get; set; } = new List<DocumentoEmpresa>();
    public ICollection<Sucursal> Sucursales { get; set; } = new List<Sucursal>();
    public ICollection<Almacen> Almacenes { get; set; } = new List<Almacen>();

    // Cuando el compañero de Tiendas tenga su entidad, se agrega aquí:
    // public ICollection<Tienda> Tiendas { get; set; } = new List<Tienda>();
}

