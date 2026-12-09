using Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace Marketplace.Data.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios", t => t.HasCheckConstraint(
            "ck_usuarios_estado",
            "estado IN ('ACTIVO', 'INACTIVO', 'SUSPENDIDO')"));

        builder.HasKey(u => u.UsuarioId);

        builder.Property(u => u.Email).HasMaxLength(150).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.PasswordHash).HasMaxLength(255).IsRequired();
        builder.Property(u => u.Nombres).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Apellidos).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Telefono).HasMaxLength(25);

        builder.Property(u => u.Estado).HasMaxLength(20).HasDefaultValue("ACTIVO");
        builder.Property(u => u.EmailVerificado).HasDefaultValue(false);

        builder.Property(u => u.CreadoEn).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(u => u.ActualizadoEn).HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}