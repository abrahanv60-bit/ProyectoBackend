using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Models;

namespace Marketplace.Data.Configurations;

public class AlmacenConfiguration : IEntityTypeConfiguration<Almacen>
{
    public void Configure(EntityTypeBuilder<Almacen> builder)
    {
        builder.ToTable("almacenes");
        builder.HasKey(a => a.AlmacenId);

        // UQ(empresa_id, codigo_almacen)
        builder.HasIndex(a => new { a.EmpresaId, a.CodigoAlmacen }).IsUnique();

        builder.Property(a => a.Nombre).HasMaxLength(120).IsRequired();
        builder.Property(a => a.CodigoAlmacen).HasMaxLength(30).IsRequired();
        builder.Property(a => a.Activo).HasDefaultValue(true);

        builder.HasOne(a => a.Empresa)
            .WithMany(e => e.Almacenes)
            .HasForeignKey(a => a.EmpresaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Sucursal)
            .WithMany(s => s.Almacenes)
            .HasForeignKey(a => a.SucursalId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(a => a.Direccion)
            .WithMany(d => d.Almacenes)
            .HasForeignKey(a => a.DireccionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}