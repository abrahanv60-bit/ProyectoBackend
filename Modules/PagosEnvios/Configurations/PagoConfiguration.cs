using Backend.Modules.PagosEnvios.Entities;
using Backend.Modules.PedidosPromociones.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.PagosEnvios.Configurations;

public class PagoConfiguration : IEntityTypeConfiguration<Pago>
{
    public void Configure(EntityTypeBuilder<Pago> builder)
    {
        builder.ToTable("pagos", table =>
        {
            table.HasCheckConstraint(
                "CK_pagos_monto",
                "monto > 0");

            table.HasCheckConstraint(
                "CK_pagos_estado_pago",
                "estado_pago IN ('PENDIENTE', 'AUTORIZADO', 'CAPTURADO', 'FALLIDO', 'REEMBOLSADO')");
        });

        builder.HasKey(p => p.PagoId);

        builder.Property(p => p.PagoId)
            .HasColumnName("pago_id")
            .ValueGeneratedOnAdd();

        builder.Property(p => p.PedidoId)
            .HasColumnName("pedido_id")
            .IsRequired();

        builder.Property(p => p.MetodoPagoId)
            .HasColumnName("metodo_pago_id")
            .IsRequired();

        builder.Property(p => p.TransaccionExternaId)
            .HasColumnName("transaccion_externa_id")
            .HasMaxLength(150);

        builder.HasIndex(p => p.TransaccionExternaId)
            .IsUnique();

        builder.Property(p => p.Monto)
            .HasColumnName("monto")
            .HasPrecision(12, 2)
            .IsRequired();

        builder.Property(p => p.Moneda)
            .HasColumnName("moneda")
            .HasColumnType("char(3)")
            .IsRequired();

        builder.Property(p => p.EstadoPago)
            .HasColumnName("estado_pago")
            .HasMaxLength(20)
            .HasDefaultValue("PENDIENTE")
            .IsRequired();

        builder.Property(p => p.RespuestaPasarela)
            .HasColumnName("respuesta_pasarela")
            .HasColumnType("jsonb");

        builder.Property(p => p.FechaPago)
            .HasColumnName("fecha_pago")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasOne(p => p.Pedido)
            .WithMany(ped => ped.Pagos)
            .HasForeignKey(p => p.PedidoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.MetodoPago)
            .WithMany()
            .HasForeignKey(p => p.MetodoPagoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}