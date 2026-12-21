using Backend.Modules.PedidosPromociones.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.PedidosPromociones.Configurations;

public class PromocionConfiguration : IEntityTypeConfiguration<Promocion>
{
    public void Configure(EntityTypeBuilder<Promocion> builder)
    {
        builder.ToTable("promociones", t =>
        {
            t.HasCheckConstraint("ck_promociones_tipo_descuento", "tipo_descuento IN ('PORCENTAJE', 'MONTO_FIJO', 'ENVIO_GRATIS')");
            t.HasCheckConstraint("ck_promociones_valor_descuento", "valor_descuento >= 0");
            t.HasCheckConstraint("ck_promociones_monto_minimo_compra", "monto_minimo_compra >= 0");
            t.HasCheckConstraint("ck_promociones_fecha_fin", "fecha_fin > fecha_inicio");
        });

        builder.HasKey(x => x.PromocionId)
            .HasName("pk_promociones");

        builder.Property(x => x.PromocionId)
            .HasColumnName("promocion_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.TiendaId)
            .HasColumnName("tienda_id");

        builder.HasIndex(x => x.TiendaId)
            .HasDatabaseName("ix_promociones_tienda_id");

        builder.Property(x => x.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.CodigoCupon)
            .HasColumnName("codigo_cupon")
            .HasMaxLength(40);

        builder.HasIndex(x => x.CodigoCupon)
            .IsUnique()
            .HasDatabaseName("uq_promociones_codigo_cupon");

        builder.Property(x => x.TipoDescuento)
            .HasColumnName("tipo_descuento")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ValorDescuento)
            .HasColumnName("valor_descuento")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(x => x.MontoMinimoCompra)
            .HasColumnName("monto_minimo_compra")
            .HasPrecision(12, 2)
            .HasDefaultValue(0.00m);

        builder.Property(x => x.FechaInicio)
            .HasColumnName("fecha_inicio")
            .IsRequired();

        builder.Property(x => x.FechaFin)
            .HasColumnName("fecha_fin")
            .IsRequired();

        builder.Property(x => x.UsosMaximos)
            .HasColumnName("usos_maximos");

        builder.Property(x => x.UsosActuales)
            .HasColumnName("usos_actuales")
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.Activa)
            .HasColumnName("activa")
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.HasOne(x => x.Tienda)
            .WithMany(t => t.Promociones)
            .HasForeignKey(x => x.TiendaId)
            .HasConstraintName("fk_promociones_tienda_id")
            .OnDelete(DeleteBehavior.Cascade);
    }
}