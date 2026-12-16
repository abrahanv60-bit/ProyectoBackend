using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.Catalogo.Configurations;

public class ProductoCategoriaConfiguration : IEntityTypeConfiguration<ProductosCategorias>
{
    public void Configure(EntityTypeBuilder<ProductosCategorias> builder)
    {
        builder.ToTable("productos_categorias");

        builder.HasKey(x => new { x.ProductoId, x.CategoriaId })
            .HasName("pk_productos_categorias");

        builder.Property(x => x.ProductoId)
            .HasColumnName("producto_id");

        builder.Property(x => x.CategoriaId)
            .HasColumnName("categoria_id");

        builder.Property(x => x.EsPrincipal)
            .HasColumnName("es_principal")
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(x => x.Producto)
            .WithMany(p => p.ProductosCategorias)
            .HasForeignKey(x => x.ProductoId)
            .HasConstraintName("fk_productos_categorias_producto_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Categoria)
            .WithMany(c => c.ProductosCategorias)
            .HasForeignKey(x => x.CategoriaId)
            .HasConstraintName("fk_productos_categorias_categoria_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}