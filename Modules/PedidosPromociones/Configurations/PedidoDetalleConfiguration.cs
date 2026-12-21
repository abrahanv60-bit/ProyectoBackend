using Backend.Modules.PedidosPromociones.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Modules.Catalogo.Entities;
using Backend.Modules.EmpresasTiendas.Entities;

namespace Backend.Modules.PedidosPromociones.Configurations;

public class PedidoDetalleConfiguration : IEntityTypeConfiguration<PedidoDetalle>
{
    public void Configure(EntityTypeBuilder<PedidoDetalle> builder)
    {
        builder.ToTable("pedidos_detalles", t =>
        {
            t.HasCheckConstraint("ck_pedidos_detalles_cantidad", "cantidad > 0");
            t.HasCheckConstraint("ck_pedidos_detalles_precio_unitario", "precio_unitario >= 0");
        });

        builder.HasKey(x => x.PedidoDetalleId)
            .HasName("pk_pedidos_detalles");

        builder.Property(x => x.PedidoDetalleId)
            .HasColumnName("pedido_detalle_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.PedidoEmpresaId)
            .HasColumnName("pedido_empresa_id")
            .IsRequired();

        builder.Property(x => x.VarianteId)
            .HasColumnName("variante_id")
            .IsRequired();

        builder.HasIndex(x => x.VarianteId)
            .HasDatabaseName("ix_pedidos_detalles_variante_id");

        builder.Property(x => x.AlmacenId)
            .HasColumnName("almacen_id");

        builder.HasIndex(x => x.AlmacenId)
            .HasDatabaseName("ix_pedidos_detalles_almacen_id");

        builder.Property(x => x.NombreProducto)
            .HasColumnName("nombre_producto")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Sku)
            .HasColumnName("sku")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(x => x.Cantidad)
            .HasColumnName("cantidad")
            .IsRequired();

        builder.Property(x => x.PrecioUnitario)
            .HasColumnName("precio_unitario")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(x => x.DescuentoLinea)
            .HasColumnName("descuento_linea")
            .HasPrecision(12, 2)
            .IsRequired()
            .HasDefaultValue(0.00m);

        builder.Property(x => x.ImpuestoLinea)
            .HasColumnName("impuesto_linea")
            .HasPrecision(12, 2)
            .IsRequired()
            .HasDefaultValue(0.00m);

        builder.Property(x => x.SubtotalLinea)
            .HasColumnName("subtotal_linea")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.HasOne(x => x.PedidoEmpresa)
            .WithMany(pe => pe.Detalles)
            .HasForeignKey(x => x.PedidoEmpresaId)
            .HasConstraintName("fk_pedidos_detalles_pedido_empresa_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Variante)
            .WithMany()
            .HasForeignKey(x => x.VarianteId)
            .HasConstraintName("fk_pedidos_detalles_variante_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Almacen)
            .WithMany()
            .HasForeignKey(x => x.AlmacenId)
            .HasConstraintName("fk_pedidos_detalles_almacen_id")
            .OnDelete(DeleteBehavior.SetNull);
    }
}