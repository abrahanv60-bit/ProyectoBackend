using Backend.Modules.EmpresasTiendas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Modules.EmpresasTiendas.Configurations;

public class TiendaConfiguration : IEntityTypeConfiguration<Tienda>
{
    public void Configure(EntityTypeBuilder<Tienda> builder)
    {
        builder.ToTable("tiendas");

        builder.HasKey(x => x.TiendaId)
            .HasName("pk_tiendas");

        builder.Property(x => x.TiendaId)
            .HasColumnName("tienda_id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.EmpresaId)
            .HasColumnName("empresa_id")
            .IsRequired();

        builder.Property(x => x.SucursalPrincipalId)
            .HasColumnName("sucursal_principal_id");

        builder.Property(x => x.NombreTienda)
            .HasColumnName("nombre_tienda")
            .HasMaxLength(120)
            .IsRequired();

        builder.Property(x => x.Slug)
            .HasColumnName("slug")
            .HasMaxLength(140)
            .IsRequired();

        builder.HasIndex(x => x.Slug)
            .IsUnique()
            .HasDatabaseName("uq_tiendas_slug");

        builder.Property(x => x.Descripcion)
            .HasColumnName("descripcion")
            .HasColumnType("text");

        builder.Property(x => x.LogoUrl)
            .HasColumnName("logo_url")
            .HasMaxLength(500);

        builder.Property(x => x.BannerUrl)
            .HasColumnName("banner_url")
            .HasMaxLength(500);

        builder.Property(x => x.MonedaDefecto)
            .HasColumnName("moneda_defecto")
            .HasMaxLength(3)
            .IsFixedLength()
            .IsRequired()
            .HasDefaultValue("USD");

        builder.Property(x => x.ZonaHoraria)
            .HasColumnName("zona_horaria")
            .HasMaxLength(50)
            .IsRequired()
            .HasDefaultValue("UTC");

        builder.Property(x => x.PoliticaDevoluciones)
            .HasColumnName("politica_devoluciones")
            .HasColumnType("text");

        builder.Property(x => x.TiempoPreparacionHoras)
            .HasColumnName("tiempo_preparacion_horas")
            .IsRequired()
            .HasDefaultValue(24)
            .HasSentinel(24);

        builder.Property(x => x.CalificacionPromedio)
            .HasColumnName("calificacion_promedio")
            .HasPrecision(3, 2)
            .IsRequired()
            .HasDefaultValue(0.00m);

        builder.Property(x => x.Estado)
            .HasColumnName("estado")
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue("ACTIVA");

        builder.Property(x => x.CreadoEn)
            .HasColumnName("creado_en")
            .IsRequired()
            .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(x => x.Empresa)
            .WithMany()
            .HasForeignKey(x => x.EmpresaId)
            .HasConstraintName("fk_tiendas_empresa_id")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.SucursalPrincipal)
            .WithMany()
            .HasForeignKey(x => x.SucursalPrincipalId)
            .HasConstraintName("fk_tiendas_sucursal_principal_id")
            .OnDelete(DeleteBehavior.SetNull);
    }
}