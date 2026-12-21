namespace Backend.Modules.PagosEnvios.Entities;

public class SeguimientoEnvio
{
    public long SeguimientoId { get; set; }
    public long EnvioId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? Ubicacion { get; set; }
    public string Descripcion { get; set; } = string.Empty;
    public DateTime FechaEvento { get; set; }

    public Envio Envio { get; set; } = null!;
}
