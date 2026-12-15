using Microsoft.EntityFrameworkCore;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Data;

public partial class AppDbContext
{
    public DbSet<Marcas> Marcas => Set<Marcas>();
    public DbSet<Categorias> Categorias => Set<Categorias>();
    public DbSet<Productos> Productos => Set<Productos>();
    public DbSet<ProductosCategorias> ProductosCategorias => Set<ProductosCategorias>();
    public DbSet<ProductosImagenes> ProductosImagenes => Set<ProductosImagenes>();
    public DbSet<Atributo> Atributos => Set<Atributo>();
    public DbSet<ProductoVariante> ProductosVariantes => Set<ProductoVariante>();
    public DbSet<VariantesAtributo> VariantesAtributos => Set<VariantesAtributo>();
}