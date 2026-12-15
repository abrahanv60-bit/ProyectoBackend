namespace Backend.Modules.Catalogo.Entities;

public class Atributo
{
    public int AtributoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string TipoDato { get; set; } = "TEXTO";
    public string? UnidadMedida { get; set; }

    public ICollection<VariantesAtributo> VariantesAtributos { get; set; } = [];
}
