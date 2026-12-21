using Backend.Modules.InventarioCompra.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.InventarioCompra.Configurations;

public class CarritoDetalleConfigurations : IEntityTypeConfiguration<CarritoDetalle>
{
    public void Configure(EntityTypeBuilder<CarritoDetalle> builder)
    {
        builder.ToTable("carritos_detalles", table =>
            table.HasCheckConstraint("ck_carritos_detalles_cantidad", "cantidad > 0"));

        builder.HasKey(x => x.CarritoDetalleId)
            .HasName("pk_carritos_detalles");

        builder.Property(x => x.CarritoDetalleId)
            .HasColumnName("carrito_detalle_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CarritoId)
            .HasColumnName("carrito_id")
            .IsRequired();

        builder.Property(x => x.VarianteId)
            .HasColumnName("variante_id")
            .IsRequired();

        builder.Property(x => x.Cantidad)
            .HasColumnName("cantidad")
            .IsRequired();

        builder.Property(x => x.AgregadoEn)
            .HasColumnName("agregado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => new { x.CarritoId, x.VarianteId })
            .IsUnique()
            .HasDatabaseName("uq_carritos_detalles_carrito_variante");

        builder.HasOne(x => x.Carrito)
            .WithMany(x => x.Detalles)
            .HasForeignKey(x => x.CarritoId)
            .HasConstraintName("fk_carritos_detalles_carrito_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ProductoVariante>()
            .WithMany()
            .HasForeignKey(x => x.VarianteId)
            .HasConstraintName("fk_carritos_detalles_variante_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}