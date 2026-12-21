using Backend.Modules.EmpresasTiendas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.EmpresasTiendas.Configurations;

public class SucursalConfiguration : IEntityTypeConfiguration<Sucursal>
{
    public void Configure(EntityTypeBuilder<Sucursal> builder)
    {
        builder.ToTable("sucursales");

        builder.HasKey(s => s.SucursalId)
            .HasName("pk_sucursales");

        builder.Property(s => s.SucursalId)
            .HasColumnName("sucursal_id")
            .ValueGeneratedOnAdd();

        builder.Property(s => s.EmpresaId)
            .HasColumnName("empresa_id")
            .IsRequired();

        builder.Property(s => s.DireccionId)
            .HasColumnName("direccion_id")
            .IsRequired();

        builder.Property(s => s.CodigoSucursal)
            .HasColumnName("codigo_sucursal")
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(s => new { s.EmpresaId, s.CodigoSucursal })
            .IsUnique()
            .HasDatabaseName("uq_sucursales_empresa_id_codigo_sucursal");

        builder.Property(s => s.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(s => s.Telefono)
            .HasColumnName("telefono")
            .HasMaxLength(25);

        builder.Property(s => s.Activa)
            .HasColumnName("activa")
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.HasOne(s => s.Empresa)
            .WithMany(e => e.Sucursales)
            .HasForeignKey(s => s.EmpresaId)
            .HasConstraintName("fk_sucursales_empresa_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.Direccion)
            .WithMany()
            .HasForeignKey(s => s.DireccionId)
            .HasConstraintName("fk_sucursales_direccion_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
