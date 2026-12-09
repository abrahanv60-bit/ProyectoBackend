using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Backend.Models;

namespace Marketplace.Data.Configurations;

public class DireccionConfiguration : IEntityTypeConfiguration<Direccion>
{
    public void Configure(EntityTypeBuilder<Direccion> builder)
    {
        builder.ToTable("direcciones");
        builder.HasKey(d => d.DireccionId);

        builder.Property(d => d.Alias).HasMaxLength(50);
        builder.Property(d => d.PaisIso).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.Property(d => d.DepartamentoEstado).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Ciudad).HasMaxLength(100).IsRequired();
        builder.Property(d => d.CodigoPostal).HasMaxLength(20).IsRequired();
        builder.Property(d => d.LineaDireccion1).HasMaxLength(200).IsRequired();
        builder.Property(d => d.LineaDireccion2).HasMaxLength(200);
        builder.Property(d => d.Referencia).HasMaxLength(255);

        builder.Property(d => d.Latitud).HasPrecision(9, 6);
        builder.Property(d => d.Longitud).HasPrecision(9, 6);

        builder.Property(d => d.EsPrincipal).HasDefaultValue(false);

        builder.HasOne(d => d.Usuario)
            .WithMany(u => u.Direcciones)
            .HasForeignKey(d => d.UsuarioId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}