using Backend.Modules.PagosEnvios.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.PagosEnvios.Configurations;

public class MetodoPagoConfiguration : IEntityTypeConfiguration<MetodoPago>
{
    public void Configure(EntityTypeBuilder<MetodoPago> builder)
    {
        builder.ToTable("metodos_pago");

        builder.HasKey(mp => mp.MetodoPagoId);

        builder.Property(mp => mp.MetodoPagoId)
            .HasColumnName("metodo_pago_id")
            .HasColumnType("smallint")
            .ValueGeneratedOnAdd();

        builder.Property(mp => mp.Codigo)
            .HasColumnName("codigo")
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(mp => mp.Codigo)
            .IsUnique();

        builder.Property(mp => mp.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(mp => mp.Proveedor)
            .HasColumnName("proveedor")
            .HasMaxLength(60)
            .IsRequired();

        builder.Property(mp => mp.Activo)
            .HasColumnName("activo")
            .HasDefaultValue(true)
            .HasSentinel(true)
            .IsRequired();
    }
}