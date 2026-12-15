using Backend.Modules.Catalogo.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.Catalogo.Configurations;

public class CategoriaConfiguration : IEntityTypeConfiguration<Categorias>
{
    public void Configure(EntityTypeBuilder<Categorias> builder)
    {
        builder.ToTable("categorias");

        builder.HasKey(x => x.CategoriaId)
            .HasName("pk_categorias");

        builder.Property(x => x.CategoriaId)
            .HasColumnName("categoria_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CategoriaPadreId)
            .HasColumnName("categoria_padre_id");

        builder.Property(x => x.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Slug)
            .HasColumnName("slug")
            .HasMaxLength(120)
            .IsRequired();

        builder.HasIndex(x => x.Slug)
            .IsUnique()
            .HasDatabaseName("uq_categorias_slug");

        builder.Property(x => x.Nivel)
            .HasColumnName("nivel")
            .IsRequired()
            .HasDefaultValue((short)1);

        builder.Property(x => x.Activa)
            .HasColumnName("activa")
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);

        builder.HasOne(x => x.CategoriaPadre)
            .WithMany(x => x.Subcategorias)
            .HasForeignKey(x => x.CategoriaPadreId)
            .HasConstraintName("fk_categorias_categoria_padre_id")
            .OnDelete(DeleteBehavior.SetNull);
    }
}