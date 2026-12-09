using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Models;

namespace Marketplace.Data.Configurations;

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

        builder.HasKey(d => d.DocumentoId);

        builder.Property(d => d.TipoDocumento).HasMaxLength(50).IsRequired();
        builder.Property(d => d.UrlArchivo).HasMaxLength(500).IsRequired();
        builder.Property(d => d.EstadoRevision).HasMaxLength(20).HasDefaultValue("PENDIENTE");
        builder.Property(d => d.SubidoEn).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(d => d.Empresa)
            .WithMany(e => e.DocumentosEmpresas)
            .HasForeignKey(d => d.EmpresaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.Revisor)
            .WithMany(u => u.DocumentosRevisados)
            .HasForeignKey(d => d.RevisadoPor)
            .OnDelete(DeleteBehavior.SetNull);
    }
}