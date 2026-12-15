using System.ComponentModel.DataAnnotations;

namespace Backend.Modules.Catalogo.DTOs;

public class CategoriaCreateDto
{
    [Range(1, int.MaxValue, ErrorMessage = "categoria_padre_id debe ser mayor que cero.")]
    public int? CategoriaPadreId { get; set; }

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    [RegularExpression(CatalogoValidaciones.PatronSlug, ErrorMessage = CatalogoValidaciones.MensajeSlug)]
    public string Slug { get; set; } = string.Empty;

    public bool Activa { get; set; } = true;
}

public class CategoriaUpdateDto
{
    [Required, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    [RegularExpression(CatalogoValidaciones.PatronSlug, ErrorMessage = CatalogoValidaciones.MensajeSlug)]
    public string Slug { get; set; } = string.Empty;

    public bool Activa { get; set; } = true;
}

public class CategoriaResponseDto
{
    public int CategoriaId { get; set; }
    public int? CategoriaPadreId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int Nivel { get; set; }
    public bool Activa { get; set; }
}

public class CategoriaArbolDto
{
    public int CategoriaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int Nivel { get; set; }
    public bool Activa { get; set; }
    public List<CategoriaArbolDto> Subcategorias { get; set; } = [];
}