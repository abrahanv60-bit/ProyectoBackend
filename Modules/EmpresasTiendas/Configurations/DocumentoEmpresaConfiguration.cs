using Backend.Modules.EmpresasTiendas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.EmpresasTiendas.Configurations;

public class DocumentoEmpresaConfiguration : IEntityTypeConfiguration<DocumentoEmpresa>
{
    public void Configure(EntityTypeBuilder<DocumentoEmpresa> builder)
    {
        builder.ToTable("documentos_empresas", t =>
        {
            t.HasCheckConstraint(
                "ck_documentos_empresas_tipo_documento",
                "tipo_documento IN ('REGISTRO_FISCAL', 'ACTA_CONSTITUTIVA', 'IDENTIDAD_REP', 'CUENTA_BANCARIA')");
            t.HasCheckConstraint(
                "ck_documentos_empresas_estado_revision",
                "estado_revision IN ('PENDIENTE', 'APROBADO', 'RECHAZADO')");
        });

        builder.HasKey(d => d.DocumentoId)
            .HasName("pk_documentos_empresas");

        builder.Property(d => d.DocumentoId)
            .HasColumnName("documento_id")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.EmpresaId)
            .HasColumnName("empresa_id")
            .IsRequired();

        builder.Property(d => d.TipoDocumento)
            .HasColumnName("tipo_documento")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(d => d.UrlArchivo)
            .HasColumnName("url_archivo")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(d => d.EstadoRevision)
            .HasColumnName("estado_revision")
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue("PENDIENTE");

        builder.Property(d => d.Observaciones)
            .HasColumnName("observaciones");

        builder.Property(d => d.RevisadoPor)
            .HasColumnName("revisado_por");

        builder.Property(d => d.SubidoEn)
            .HasColumnName("subido_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(d => d.Empresa)
            .WithMany(e => e.DocumentosEmpresas)
            .HasForeignKey(d => d.EmpresaId)
            .HasConstraintName("fk_documentos_empresas_empresa_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.Revisor)
            .WithMany()
            .HasForeignKey(d => d.RevisadoPor)
            .HasConstraintName("fk_documentos_empresas_revisado_por")
            .OnDelete(DeleteBehavior.NoAction);
    }
}