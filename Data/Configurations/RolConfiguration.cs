using Backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Marketplace.Data.Configurations;

public class RolConfiguration : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("roles", t => t.HasCheckConstraint(
            "ck_roles_ambito",
            "ambito IN ('PLATAFORMA', 'EMPRESA')"));

        builder.HasKey(r => r.RolId);

        builder.Property(r => r.Nombre).HasMaxLength(50).IsRequired();
        builder.HasIndex(r => r.Nombre).IsUnique();

        builder.Property(r => r.Ambito).HasMaxLength(20).IsRequired();
        builder.Property(r => r.Descripcion).HasMaxLength(255).IsRequired();
    }
}