using Backend.Modules.InventarioCompra.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.InventarioCompra.Configurations;

public class CarritoConfigurations : IEntityTypeConfiguration<Carrito>
{
    public void Configure(EntityTypeBuilder<Carrito> builder)
    {
        builder.ToTable("carritos", table =>
        {
            table.HasCheckConstraint(
                "ck_carritos_estado",
                "estado IN ('ACTIVO', 'CONVERTIDO', 'ABANDONADO')");
            table.HasCheckConstraint(
                "ck_carritos_usuario_o_token",
                "usuario_id IS NOT NULL OR token_sesion IS NOT NULL");
        });

        builder.HasKey(x => x.CarritoId)
            .HasName("pk_carritos");

        builder.Property(x => x.CarritoId)
            .HasColumnName("carrito_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UsuarioId)
            .HasColumnName("usuario_id");

        builder.Property(x => x.TokenSesion)
            .HasColumnName("token_sesion")
            .HasMaxLength(120);

        builder.HasIndex(x => x.TokenSesion)
            .IsUnique()
            .HasDatabaseName("uq_carritos_token_sesion");

        builder.HasIndex(x => x.UsuarioId, "uq_carritos_usuario_activo")
            .IsUnique()
            .HasDatabaseName("uq_carritos_usuario_activo")
            .HasFilter("estado = 'ACTIVO' AND usuario_id IS NOT NULL");

        builder.Property(x => x.Estado)
            .HasColumnName("estado")
            .HasDefaultValue(CarritoEstados.ACTIVO)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.CreadoEn)
            .HasColumnName("creado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.Property(x => x.ActualizadoEn)
            .HasColumnName("actualizado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .HasConstraintName("fk_carritos_usuario_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Detalles)
            .WithOne(x => x.Carrito)
            .HasForeignKey(x => x.CarritoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}