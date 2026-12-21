using Backend.Modules.PedidosPromociones.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.PedidosPromociones.Configurations;

public class PedidoEmpresaConfiguration : IEntityTypeConfiguration<PedidoEmpresa>
{
    public void Configure(EntityTypeBuilder<PedidoEmpresa> builder)
    {
        builder.ToTable("pedidos_empresas");

        builder.HasKey(x => x.PedidoEmpresaId)
            .HasName("pk_pedidos_empresas");

        builder.Property(x => x.PedidoEmpresaId)
            .HasColumnName("pedido_empresa_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.PedidoId)
            .HasColumnName("pedido_id")
            .IsRequired();

        builder.Property(x => x.TiendaId)
            .HasColumnName("tienda_id")
            .IsRequired();

        builder.HasIndex(x => x.TiendaId)
            .HasDatabaseName("ix_pedidos_empresas_tienda_id");

        builder.HasIndex(x => new { x.PedidoId, x.TiendaId })
            .IsUnique()
            .HasDatabaseName("uq_pedidos_empresas_pedido_tienda");

        builder.Property(x => x.EstadoId)
            .HasColumnName("estado_id")
            .IsRequired();

        builder.Property(x => x.PromocionTiendaId)
            .HasColumnName("promocion_tienda_id");

        builder.Property(x => x.Subtotal)
            .HasColumnName("subtotal")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(x => x.Descuento)
            .HasColumnName("descuento")
            .HasPrecision(12, 2)
            .IsRequired()
            .HasDefaultValue(0.00m);

        builder.Property(x => x.CostoEnvio)
            .HasColumnName("costo_envio")
            .HasPrecision(12, 2)
            .IsRequired()
            .HasDefaultValue(0.00m);

        builder.Property(x => x.Impuestos)
            .HasColumnName("impuestos")
            .HasPrecision(12, 2)
            .IsRequired()
            .HasDefaultValue(0.00m);

        builder.Property(x => x.TotalSubpedido)
            .HasColumnName("total_subpedido")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(x => x.PorcentajeComisionAplicado)
            .HasColumnName("porcentaje_comision_aplicado")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(x => x.MontoComision)
            .HasColumnName("monto_comision")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(x => x.MontoNetoEmpresa)
            .HasColumnName("monto_neto_empresa")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(x => x.CreadoEn)
            .HasColumnName("creado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(x => x.Pedido)
            .WithMany(p => p.PedidosEmpresas)
            .HasForeignKey(x => x.PedidoId)
            .HasConstraintName("fk_pedidos_empresas_pedido_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Estado)
            .WithMany(e => e.PedidosEmpresas)
            .HasForeignKey(x => x.EstadoId)
            .HasConstraintName("fk_pedidos_empresas_estado_id")
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PromocionTienda)
            .WithMany(p => p.PedidosEmpresas)
            .HasForeignKey(x => x.PromocionTiendaId)
            .HasConstraintName("fk_pedidos_empresas_promocion_tienda_id")
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Tienda)
            .WithMany(t => t.PedidosEmpresas)
            .HasForeignKey(x => x.TiendaId)
            .HasConstraintName("fk_pedidos_empresas_tienda_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}