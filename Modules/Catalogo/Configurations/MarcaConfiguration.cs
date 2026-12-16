using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.Catalogo.Configurations;

public class MarcaConfiguration : IEntityTypeConfiguration<Marcas>
{
    public void Configure(EntityTypeBuilder<Marcas> builder)
    {
        builder.ToTable("marcas");

        builder.HasKey(x => x.MarcaId)
            .HasName("pk_marcas");

        builder.Property(x => x.MarcaId)
            .HasColumnName("marca_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => x.Nombre)
            .IsUnique()
            .HasDatabaseName("uq_marcas_nombre");

        builder.Property(x => x.Slug)
            .HasColumnName("slug")
            .HasMaxLength(120)
            .IsRequired();

        builder.HasIndex(x => x.Slug)
            .IsUnique()
            .HasDatabaseName("uq_marcas_slug");

        builder.Property(x => x.LogoUrl)
            .HasColumnName("logo_url")
            .HasMaxLength(500);

        builder.Property(x => x.Activa)
            .HasColumnName("activa")
            .IsRequired()
            .HasDefaultValue(true)
            .HasSentinel(true);
    }
}