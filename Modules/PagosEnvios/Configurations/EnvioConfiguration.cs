using Backend.Modules.PagosEnvios.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.PagosEnvios.Configurations;

public class EnvioConfiguration : IEntityTypeConfiguration<Envio>
{
    public void Configure(EntityTypeBuilder<Envio> builder)
    {
        builder.ToTable("envios", table =>
        {
            table.HasCheckConstraint(
                "CK_envios_costo_envio",
                "costo_envio >= 0");

            table.HasCheckConstraint(
                "CK_envios_estado_envio",
                "estado_envio IN ('PENDIENTE', 'ETIQUETA_CREADA', 'EN_TRANSITO', 'ENTREGADO', 'DEVUELTO')");
        });

        builder.HasKey(e => e.EnvioId);

        builder.Property(e => e.EnvioId)
            .HasColumnName("envio_id")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.PedidoEmpresaId)
            .HasColumnName("pedido_empresa_id")
            .IsRequired();

        builder.Property(e => e.AlmacenOrigenId)
            .HasColumnName("almacen_origen_id");

        builder.Property(e => e.Transportadora)
            .HasColumnName("transportadora")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(e => e.NumeroGuia)
            .HasColumnName("numero_guia")
            .HasMaxLength(100);

        builder.Property(e => e.UrlRastreo)
            .HasColumnName("url_rastreo")
            .HasMaxLength(500);

        builder.Property(e => e.CostoEnvio)
            .HasColumnName("costo_envio")
            .HasPrecision(12, 2)
            .HasDefaultValue(0.00m)
            .IsRequired();

        builder.Property(e => e.EstadoEnvio)
            .HasColumnName("estado_envio")
            .HasMaxLength(30)
            .HasDefaultValue("PENDIENTE")
            .IsRequired();

        builder.Property(e => e.FechaDespacho)
            .HasColumnName("fecha_despacho");

        builder.Property(e => e.FechaEstimadaEntrega)
            .HasColumnName("fecha_estimada_entrega")
            .HasColumnType("date");

        builder.Property(e => e.FechaEntregaReal)
            .HasColumnName("fecha_entrega_real");


        builder.HasOne<Backend.Modules.EmpresasTiendas.Entities.Almacen>()
            .WithMany()
            .HasForeignKey(e => e.AlmacenOrigenId)
            .HasConstraintName("fk_envios_almacen_origen_id")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Backend.Modules.PedidosPromociones.Entities.PedidoEmpresa>()
            .WithMany()
            .HasForeignKey(e => e.PedidoEmpresaId)
            .HasConstraintName("fk_envios_pedido_empresa_id")
            .OnDelete(DeleteBehavior.NoAction);
    }
}