namespace Backend.Modules.Catalogo.Entities;

public class Categorias
{
    public int CategoriaId { get; set; }
    public int? CategoriaPadreId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public short Nivel { get; set; } = 1;
    public bool Activa { get; set; } = true;
    public Categorias? CategoriaPadre { get; set; }
    public ICollection<Categorias> Subcategorias { get; set; } = [];
    public ICollection<ProductosCategorias> ProductosCategorias { get; set; } = [];
}