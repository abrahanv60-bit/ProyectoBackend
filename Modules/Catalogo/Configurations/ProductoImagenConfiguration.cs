using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.Catalogo.Configurations;

public class ProductoImagenConfiguration : IEntityTypeConfiguration<ProductosImagenes>
{
    public void Configure(EntityTypeBuilder<ProductosImagenes> builder)
    {
        builder.ToTable("productos_imagenes");

        builder.HasKey(x => x.ImagenId)
            .HasName("pk_productos_imagenes");

        builder.Property(x => x.ImagenId)
            .HasColumnName("imagen_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(x => x.VarianteId)
            .HasColumnName("variante_id");

        builder.Property(x => x.Url)
            .HasColumnName("url")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.TextoAlternativo)
            .HasColumnName("texto_alternativo")
            .HasMaxLength(150);

        builder.Property(x => x.Orden)
            .HasColumnName("orden")
            .IsRequired()
            .HasDefaultValue((short)0);

        builder.Property(x => x.EsPortada)
            .HasColumnName("es_portada")
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(x => x.Productos)
            .WithMany(p => p.ProductosImagenes)
            .HasForeignKey(x => x.ProductoId)
            .HasConstraintName("fk_productos_imagenes_producto_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Variante)
            .WithMany()
            .HasForeignKey(x => x.VarianteId)
            .HasConstraintName("fk_productos_imagenes_variante_id")
            .OnDelete(DeleteBehavior.SetNull);
    }
}