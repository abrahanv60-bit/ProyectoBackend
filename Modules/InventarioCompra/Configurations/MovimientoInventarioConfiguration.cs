using Backend.Modules.InventarioCompra.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.InventarioCompra.Configurations;

public class MovimientoInventarioConfiguration : IEntityTypeConfiguration<MovimientoInventario>
{
    public void Configure(EntityTypeBuilder<MovimientoInventario> builder)
    {
        builder.ToTable("movimientos_inventario", t =>
        {
            t.HasCheckConstraint(
                "ck_movimientos_inventario_tipo_movimiento",
                "tipo_movimiento IN ('ENTRADA', 'SALIDA', 'RESERVA', 'LIBERACION', 'DESPACHO', 'AJUSTE', 'DEVOLUCION')");
            t.HasCheckConstraint("ck_movimientos_inventario_cantidad", "cantidad <> 0");
        });

        builder.HasKey(x => x.MovimientoId)
            .HasName("pk_movimientos_inventario");

        builder.Property(x => x.MovimientoId)
            .HasColumnName("movimiento_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.InventarioId)
            .HasColumnName("inventario_id")
            .IsRequired();

        builder.Property(x => x.UsuarioId)
            .HasColumnName("usuario_id");

        builder.Property(x => x.TipoMovimiento)
            .HasColumnName("tipo_movimiento")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Cantidad)
            .HasColumnName("cantidad")
            .IsRequired();

        builder.Property(x => x.StockAnterior)
            .HasColumnName("stock_anterior")
            .IsRequired();

        builder.Property(x => x.StockNuevo)
            .HasColumnName("stock_nuevo")
            .IsRequired();

        builder.Property(x => x.ReferenciaTipo)
            .HasColumnName("referencia_tipo")
            .HasMaxLength(30);

        builder.Property(x => x.ReferenciaId)
            .HasColumnName("referencia_id");

        builder.Property(x => x.Motivo)
            .HasColumnName("motivo")
            .HasMaxLength(255);

        builder.Property(x => x.CreadoEn)
            .HasColumnName("creado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(x => x.Inventario)
            .WithMany(i => i.Movimientos)
            .HasForeignKey(x => x.InventarioId)
            .HasConstraintName("fk_movimientos_inventario_inventario_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .HasConstraintName("fk_movimientos_inventario_usuario_id")
            .OnDelete(DeleteBehavior.NoAction);
    }
}