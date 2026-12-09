using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Models;

namespace Marketplace.Data.Configurations;

public class EmpresaUsuarioConfiguration : IEntityTypeConfiguration<EmpresaUsuario>
{
    public void Configure(EntityTypeBuilder<EmpresaUsuario> builder)
    {
        builder.ToTable("empresas_usuarios");
        builder.HasKey(eu => eu.EmpresaUsuarioId);

        // UQ(empresa_id, usuario_id)
        builder.HasIndex(eu => new { eu.EmpresaId, eu.UsuarioId }).IsUnique();

        builder.Property(eu => eu.Activo).HasDefaultValue(true);
        builder.Property(eu => eu.CreadoEn).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(eu => eu.Empresa)
            .WithMany(e => e.EmpresasUsuarios)
            .HasForeignKey(eu => eu.EmpresaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(eu => eu.Usuario)
            .WithMany(u => u.EmpresasUsuarios)
            .HasForeignKey(eu => eu.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(eu => eu.Rol)
            .WithMany(r => r.EmpresasUsuarios)
            .HasForeignKey(eu => eu.RolId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}