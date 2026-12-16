using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.Catalogo.DTOs;

public class MarcaCreateDto
{
    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    [RegularExpression(CatalogoValidaciones.PatronSlug, ErrorMessage = CatalogoValidaciones.MensajeSlug)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    public bool Activa { get; set; } = true;
}

public class MarcaUpdateDto
{
    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    [RegularExpression(CatalogoValidaciones.PatronSlug, ErrorMessage = CatalogoValidaciones.MensajeSlug)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? LogoUrl { get; set; }

    public bool Activa { get; set; } = true;
}

public class MarcaResponseDto
{
    public int MarcaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public bool Activa { get; set; }
}