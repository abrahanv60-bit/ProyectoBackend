using Backend.Modules.PagosEnvios.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.PagosEnvios.Configurations;

public class SeguimientoEnvioConfiguration
    : IEntityTypeConfiguration<SeguimientoEnvio>
{
    public void Configure(EntityTypeBuilder<SeguimientoEnvio> builder)
    {
        builder.ToTable("seguimiento_envios");

        builder.HasKey(s => s.SeguimientoId);

        builder.Property(s => s.SeguimientoId)
            .HasColumnName("seguimiento_id")
            .ValueGeneratedOnAdd();

        builder.Property(s => s.EnvioId)
            .HasColumnName("envio_id")
            .IsRequired();

        builder.Property(s => s.Estado)
            .HasColumnName("estado")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.Ubicacion)
            .HasColumnName("ubicacion")
            .HasMaxLength(150);

        builder.Property(s => s.Descripcion)
            .HasColumnName("descripcion")
            .HasMaxLength(300)
            .IsRequired();

        builder.Property(s => s.FechaEvento)
            .HasColumnName("fecha_evento")
            .IsRequired();

        builder.HasOne(s => s.Envio)
            .WithMany(e => e.Seguimientos)
            .HasForeignKey(s => s.EnvioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}