using Backend.Modules.EmpresasTiendas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.EmpresasTiendas.Configurations;

public class EmpresaUsuarioConfiguration : IEntityTypeConfiguration<EmpresaUsuario>
{
    public void Configure(EntityTypeBuilder<EmpresaUsuario> builder)
    {
        builder.ToTable("empresas_usuarios");

        builder.HasKey(eu => eu.EmpresaUsuarioId)
            .HasName("pk_empresas_usuarios");

        builder.Property(eu => eu.EmpresaUsuarioId)
            .HasColumnName("empresa_usuario_id")
            .ValueGeneratedOnAdd();

        builder.Property(eu => eu.EmpresaId)
            .HasColumnName("empresa_id")
            .IsRequired();

        builder.Property(eu => eu.UsuarioId)
            .HasColumnName("usuario_id")
            .IsRequired();

        builder.Property(eu => eu.RolId)
            .HasColumnName("rol_id")
            .IsRequired();

        builder.HasIndex(eu => new { eu.EmpresaId, eu.UsuarioId })
            .IsUnique()
            .HasDatabaseName("uq_empresas_usuarios_empresa_id_usuario_id");

        builder.Property(eu => eu.Activo)
            .HasColumnName("activo")
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.Property(eu => eu.CreadoEn)
            .HasColumnName("creado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(eu => eu.Empresa)
            .WithMany(e => e.EmpresasUsuarios)
            .HasForeignKey(eu => eu.EmpresaId)
            .HasConstraintName("fk_empresas_usuarios_empresa_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(eu => eu.Usuario)
            .WithMany()
            .HasForeignKey(eu => eu.UsuarioId)
            .HasConstraintName("fk_empresas_usuarios_usuario_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(eu => eu.Rol)
            .WithMany()
            .HasForeignKey(eu => eu.RolId)
            .HasConstraintName("fk_empresas_usuarios_rol_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
