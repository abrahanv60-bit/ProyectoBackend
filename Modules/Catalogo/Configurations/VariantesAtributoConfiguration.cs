using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.Catalogo.Configurations;

public class VariantesAtributoConfiguration : IEntityTypeConfiguration<VariantesAtributo>
{
    public void Configure(EntityTypeBuilder<VariantesAtributo> builder)
    {
        builder.ToTable("variantes_atributos");

        builder.HasKey(x => new { x.VarianteId, x.AtributoId })
            .HasName("pk_variantes_atributos");

        builder.Property(x => x.VarianteId)
            .HasColumnName("variante_id");

        builder.Property(x => x.AtributoId)
            .HasColumnName("atributo_id");

        builder.Property(x => x.Valor)
            .HasColumnName("valor")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasOne(x => x.Variante)
            .WithMany(v => v.VariantesAtributos)
            .HasForeignKey(x => x.VarianteId)
            .HasConstraintName("fk_variantes_atributos_variante_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Atributo)
            .WithMany(a => a.VariantesAtributos)
            .HasForeignKey(x => x.AtributoId)
            .HasConstraintName("fk_variantes_atributos_atributo_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
