using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Modules.Catalogo.Entities;

namespace ProyectoBackend_PW2.Modules.Catalogo.Configurations;

public class AtributoConfiguration : IEntityTypeConfiguration<Atributo>
{
    public void Configure(EntityTypeBuilder<Atributo> builder)
    {
        builder.ToTable("atributos", t =>
        {
            t.HasCheckConstraint(
                "ck_atributos_tipo_dato",
                "tipo_dato IN ('TEXTO', 'NUMERO', 'COLOR_HEX')");
        });

        builder.HasKey(x => x.AtributoId)
            .HasName("pk_atributos");

        builder.Property(x => x.AtributoId)
            .HasColumnName("atributo_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(80)
            .IsRequired();

        builder.HasIndex(x => x.Nombre)
            .IsUnique()
            .HasDatabaseName("uq_atributos_nombre");

        builder.Property(x => x.TipoDato)
            .HasColumnName("tipo_dato")
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue("TEXTO");

        builder.Property(x => x.UnidadMedida)
            .HasColumnName("unidad_medida")
            .HasMaxLength(20);
    }
}
