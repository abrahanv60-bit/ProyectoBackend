using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Models;

namespace Marketplace.Data.Configurations;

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

        builder.HasKey(e => e.EmpresaId);

        builder.Property(e => e.RazonSocial).HasMaxLength(200).IsRequired();
        builder.Property(e => e.NombreComercial).HasMaxLength(150).IsRequired();

        builder.Property(e => e.IdentificacionFiscal).HasMaxLength(30).IsRequired();
        builder.HasIndex(e => e.IdentificacionFiscal).IsUnique();

        builder.Property(e => e.EmailCorporativo).HasMaxLength(150).IsRequired();
        builder.Property(e => e.TelefonoCorporativo).HasMaxLength(25);

        builder.Property(e => e.EstadoVerificacion).HasMaxLength(20).HasDefaultValue("PENDIENTE");

        builder.Property(e => e.TasaComisionBase)
            .HasPrecision(5, 2)
            .HasDefaultValue(10.00m);

        builder.Property(e => e.CreadoEn).HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}