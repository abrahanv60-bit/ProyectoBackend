using Backend.Modules.InventarioCompra.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.InventarioCompra.Configurations;

public class ListaDeseoConfiguration : IEntityTypeConfiguration<ListaDeseo>
{
    public void Configure(EntityTypeBuilder<ListaDeseo> builder)
    {
        builder.ToTable("listas_deseos");

        builder.HasKey(x => x.ListaDeseoId)
            .HasName("pk_listas_deseos");

        builder.Property(x => x.ListaDeseoId)
            .HasColumnName("lista_deseo_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UsuarioId)
            .HasColumnName("usuario_id")
            .IsRequired();

        builder.Property(x => x.VarianteId)
            .HasColumnName("variante_id")
            .IsRequired();

        builder.Property(x => x.CreadoEn)
            .HasColumnName("creado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(x => new { x.UsuarioId, x.VarianteId })
            .IsUnique()
            .HasDatabaseName("uq_listas_deseos_usuario_variante");

        builder.HasOne(x => x.Usuario)
            .WithMany()
            .HasForeignKey(x => x.UsuarioId)
            .HasConstraintName("fk_listas_deseos_usuario_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ProductoVariante>()
            .WithMany()
            .HasForeignKey(x => x.VarianteId)
            .HasConstraintName("fk_listas_deseos_variante_id")
            .OnDelete(DeleteBehavior.NoAction);
    }
}