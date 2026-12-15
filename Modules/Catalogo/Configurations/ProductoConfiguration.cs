using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.Catalogo.Configurations;

public class ProductoConfiguration : IEntityTypeConfiguration<Productos>
{
    public void Configure(EntityTypeBuilder<Productos> builder)
    {
        builder.ToTable("productos", t =>
        {
            t.HasCheckConstraint(
                "ck_productos_tipo_producto",
                "tipo_producto IN ('FISICO', 'DIGITAL', 'SERVICIO')");
            t.HasCheckConstraint(
                "ck_productos_estado",
                "estado IN ('BORRADOR', 'PUBLICADO', 'ARCHIVADO')");
        });

        builder.HasKey(x => x.ProductoId)
            .HasName("pk_productos");

        builder.Property(x => x.ProductoId)
            .HasColumnName("producto_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.TiendaId)
            .HasColumnName("tienda_id")
            .IsRequired();

        builder.Property(x => x.MarcaId)
            .HasColumnName("marca_id");

        builder.Property(x => x.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Slug)
            .HasColumnName("slug")
            .HasMaxLength(220)
            .IsRequired();

        builder.HasIndex(x => new { x.TiendaId, x.Slug })
            .IsUnique()
            .HasDatabaseName("uq_productos_tienda_id_slug");

        builder.Property(x => x.DescripcionCorta)
            .HasColumnName("descripcion_corta")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.DescripcionLarga)
            .HasColumnName("descripcion_larga")
            .HasColumnType("text");

        builder.Property(x => x.TipoProducto)
            .HasColumnName("tipo_producto")
            .HasMaxLength(254)
            .IsRequired()
            .HasDefaultValue("FISICO");

        builder.Property(x => x.Estado)
            .HasColumnName("estado")
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue("BORRADOR");

        builder.Property(x => x.CreadoEn)
            .HasColumnName("creado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(x => x.Marca)
            .WithMany(m => m.Productos)
            .HasForeignKey(x => x.MarcaId)
            .HasConstraintName("fk_productos_marca_id")
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Tienda)
            .WithMany(t => t.Productos)
            .HasForeignKey(x => x.TiendaId)
            .HasConstraintName("fk_productos_tienda_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}