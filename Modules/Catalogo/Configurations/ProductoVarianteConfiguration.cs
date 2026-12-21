using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.Catalogo.Configurations;

public class ProductoVarianteConfiguration : IEntityTypeConfiguration<ProductoVariante>
{
    public void Configure(EntityTypeBuilder<ProductoVariante> builder)
    {
        builder.ToTable("productos_variantes", t =>
        {
            t.HasCheckConstraint("ck_productos_variantes_precio", "precio >= 0");
            t.HasCheckConstraint("ck_productos_variantes_precio_comparacion", "precio_comparacion >= 0");
            t.HasCheckConstraint("ck_productos_variantes_peso_kg", "peso_kg >= 0");
        });

        builder.HasKey(x => x.VarianteId)
            .HasName("pk_productos_variantes");

        builder.Property(x => x.VarianteId)
            .HasColumnName("variante_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ProductoId)
            .HasColumnName("producto_id")
            .IsRequired();

        builder.Property(x => x.Sku)
            .HasColumnName("sku")
            .HasMaxLength(60)
            .IsRequired();

        builder.HasIndex(x => new { x.ProductoId, x.Sku })
            .IsUnique()
            .HasDatabaseName("uq_productos_variantes_producto_id_sku");

        builder.Property(x => x.CodigoBarras)
            .HasColumnName("codigo_barras")
            .HasMaxLength(50);

        builder.Property(x => x.Precio)
            .HasColumnName("precio")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(x => x.PrecioComparacion)
            .HasColumnName("precio_comparacion")
            .HasPrecision(12, 2);

        builder.Property(x => x.PesoKg)
            .HasColumnName("peso_kg")
            .HasPrecision(8, 3);

        builder.Property(x => x.EsDefault)
            .HasColumnName("es_default")
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.Activa)
            .HasColumnName("activa")
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.HasOne(x => x.Producto)
            .WithMany(p => p.Variantes)
            .HasForeignKey(x => x.ProductoId)
            .HasConstraintName("fk_productos_variantes_producto_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
