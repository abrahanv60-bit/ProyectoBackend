namespace Backend.Modules.Catalogo.Entities;

public class ProductosCategorias
{
    public long ProductoId { get; set; }
    public int CategoriaId { get; set; }
    public bool EsPrincipal { get; set; }
    public Productos Producto { get; set; } = null!;
    public Categorias Categoria { get; set; } = null!;
}