using Backend.Modules.EmpresasTiendas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.EmpresasTiendas.Configurations;

public class EmpresaConfiguration : IEntityTypeConfiguration<Empresa>
{
    public void Configure(EntityTypeBuilder<Empresa> builder)
    {
        builder.ToTable("empresas", t =>
        {
            t.HasCheckConstraint(
                "ck_empresas_estado_verificacion",
                "estado_verificacion IN ('PENDIENTE', 'VERIFICADA', 'RECHAZADA', 'BLOQUEADA')");
            t.HasCheckConstraint(
                "ck_empresas_tasa_comision_base",
                "tasa_comision_base >= 0 AND tasa_comision_base <= 100");
        });

        builder.HasKey(e => e.EmpresaId)
            .HasName("pk_empresas");

        builder.Property(e => e.EmpresaId)
            .HasColumnName("empresa_id")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.RazonSocial)
            .HasColumnName("razon_social")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.NombreComercial)
            .HasColumnName("nombre_comercial")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(e => e.IdentificacionFiscal)
            .HasColumnName("identificacion_fiscal")
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(e => e.IdentificacionFiscal)
            .IsUnique()
            .HasDatabaseName("uq_empresas_identificacion_fiscal");

        builder.Property(e => e.EmailCorporativo)
            .HasColumnName("email_corporativo")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(e => e.TelefonoCorporativo)
            .HasColumnName("telefono_corporativo")
            .HasMaxLength(25);

        builder.Property(e => e.EstadoVerificacion)
            .HasColumnName("estado_verificacion")
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue("PENDIENTE");

        builder.Property(e => e.TasaComisionBase)
            .HasColumnName("tasa_comision_base")
            .HasPrecision(5, 2)
            .IsRequired()
            .HasDefaultValue(10.00m)
            .HasSentinel(10.00m);

        builder.Property(e => e.CreadoEn)
            .HasColumnName("creado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}
