namespace Backend.Modules.Catalogo.DTOs;

public static class CatalogoValidaciones
{
    public const string PatronSlug = @"^[a-z0-9]+(?:-[a-z0-9]+)*$";
    public const string MensajeSlug = "El slug solo admite minúsculas, números y guiones (ej: mi-producto).";

    public const string PatronTipoProducto = "^(FISICO|DIGITAL|SERVICIO)$";
    public const string MensajeTipoProducto = "tipo_producto debe ser FISICO, DIGITAL o SERVICIO.";

    public const string PatronEstadoProducto = "^(BORRADOR|PUBLICADO|ARCHIVADO)$";
    public const string MensajeEstadoProducto = "estado debe ser BORRADOR, PUBLICADO o ARCHIVADO.";
}