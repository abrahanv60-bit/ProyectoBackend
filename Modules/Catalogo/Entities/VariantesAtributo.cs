namespace Backend.Modules.Catalogo.Entities;

public class VariantesAtributo
{
    public long VarianteId { get; set; }
    public int AtributoId { get; set; }
    public string Valor { get; set; } = string.Empty;

    public ProductoVariante Variante { get; set; } = null!;
    public Atributo Atributo { get; set; } = null!;
}
