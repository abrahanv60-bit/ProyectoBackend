namespace Backend.Modules.Catalogo.Entities;

public class Marcas
{
    public int MarcaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public bool Activa { get; set; } = true;
    public ICollection<Productos> Productos { get; set; } = [];
}