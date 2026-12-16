using Microsoft.EntityFrameworkCore;
using Backend.Modules.EmpresasTiendas.Entities;

namespace Backend.Data;

public partial class AppDbContext
{
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<EmpresaUsuario> EmpresasUsuarios => Set<EmpresaUsuario>();
    public DbSet<DocumentoEmpresa> DocumentosEmpresas => Set<DocumentoEmpresa>();
    public DbSet<Sucursal> Sucursales => Set<Sucursal>();
    public DbSet<Almacen> Almacenes => Set<Almacen>();
    public DbSet<Tienda> Tiendas => Set<Tienda>();
}