using Backend.Modules.InventarioCompra.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.InventarioCompra.Configurations;

public class InventarioConfiguration : IEntityTypeConfiguration<Inventario>
{
    public void Configure(EntityTypeBuilder<Inventario> builder)
    {
        builder.ToTable("inventarios", t =>
        {
            t.HasCheckConstraint("ck_inventarios_stock_disponible", "stock_disponible >= 0");
            t.HasCheckConstraint("ck_inventarios_stock_reservado", "stock_reservado >= 0");
            t.HasCheckConstraint("ck_inventarios_stock_minimo", "stock_minimo >= 0");
        });

        builder.HasKey(x => x.InventarioId)
            .HasName("pk_inventarios");

        builder.Property(x => x.InventarioId)
            .HasColumnName("inventario_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.AlmacenId)
            .HasColumnName("almacen_id")
            .IsRequired();

        builder.Property(x => x.VarianteId)
            .HasColumnName("variante_id")
            .IsRequired();

        builder.HasIndex(x => new { x.AlmacenId, x.VarianteId })
            .IsUnique()
            .HasDatabaseName("uq_inventarios_almacen_id_variante_id");

        builder.Property(x => x.StockDisponible)
            .HasColumnName("stock_disponible")
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.StockReservado)
            .HasColumnName("stock_reservado")
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.StockMinimo)
            .HasColumnName("stock_minimo")
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.ActualizadoEn)
            .HasColumnName("actualizado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(x => x.Almacen)
            .WithMany()
            .HasForeignKey(x => x.AlmacenId)
            .HasConstraintName("fk_inventarios_almacen_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Variante)
            .WithMany()
            .HasForeignKey(x => x.VarianteId)
            .HasConstraintName("fk_inventarios_variante_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
