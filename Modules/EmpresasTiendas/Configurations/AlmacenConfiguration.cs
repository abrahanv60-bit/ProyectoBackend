using Backend.Modules.EmpresasTiendas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.EmpresasTiendas.Configurations;

public class AlmacenConfiguration : IEntityTypeConfiguration<Almacen>
{
    public void Configure(EntityTypeBuilder<Almacen> builder)
    {
        builder.ToTable("almacenes");

        builder.HasKey(a => a.AlmacenId)
            .HasName("pk_almacenes");

        builder.Property(a => a.AlmacenId)
            .HasColumnName("almacen_id")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.EmpresaId)
            .HasColumnName("empresa_id")
            .IsRequired();

        builder.Property(a => a.SucursalId)
            .HasColumnName("sucursal_id");

        builder.Property(a => a.DireccionId)
            .HasColumnName("direccion_id")
            .IsRequired();

        builder.Property(a => a.CodigoAlmacen)
            .HasColumnName("codigo_almacen")
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(a => new { a.EmpresaId, a.CodigoAlmacen })
            .IsUnique()
            .HasDatabaseName("uq_almacenes_empresa_id_codigo_almacen");

        builder.Property(a => a.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(a => a.Activo)
            .HasColumnName("activo")
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.HasOne(a => a.Empresa)
            .WithMany(e => e.Almacenes)
            .HasForeignKey(a => a.EmpresaId)
            .HasConstraintName("fk_almacenes_empresa_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Sucursal)
            .WithMany(s => s.Almacenes)
            .HasForeignKey(a => a.SucursalId)
            .HasConstraintName("fk_almacenes_sucursal_id")
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(a => a.Direccion)
            .WithMany()
            .HasForeignKey(a => a.DireccionId)
            .HasConstraintName("fk_almacenes_direccion_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
