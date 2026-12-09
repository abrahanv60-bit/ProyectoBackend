using Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Modelos base (coordinar con el equipo cuando entreguen su versión definitiva)
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Direccion> Direcciones => Set<Direccion>();

    // Módulo B: Empresas, Sucursales y Tiendas (multi-tenancy)
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<EmpresaUsuario> EmpresasUsuarios => Set<EmpresaUsuario>();
    public DbSet<DocumentoEmpresa> DocumentosEmpresas => Set<DocumentoEmpresa>();
    public DbSet<Sucursal> Sucursales => Set<Sucursal>();
    public DbSet<Almacen> Almacenes => Set<Almacen>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Carga automáticamente todas las clases IEntityTypeConfiguration<T>
        // de este ensamblado (incluidas las que agreguen tus compañeros).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}