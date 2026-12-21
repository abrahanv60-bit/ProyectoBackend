using Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Modules.Catalogo.DTOs;
using Backend.Modules.Catalogo.Entities;
using Backend.Modules.UsuariosSeguridad.Services;

namespace Backend.Modules.Catalogo.Controllers;

[ApiController]
[Route("api/productos")]
[AppAuthorize]
public class ProductosController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProductosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<ProductoResponseDto>>> GetAll(
        [FromQuery] long? tiendaId,
        [FromQuery] int? marcaId,
        [FromQuery] int? categoriaId,
        [FromQuery] string? estado,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var query = ConsultaCompleta().AsNoTracking();

        if (tiendaId.HasValue)
            query = query.Where(p => p.TiendaId == tiendaId.Value);

        if (marcaId.HasValue)
            query = query.Where(p => p.MarcaId == marcaId.Value);

        if (categoriaId.HasValue)
            query = query.Where(p => p.ProductosCategorias.Any(pc => pc.CategoriaId == categoriaId.Value));

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoNormalizado = estado.Trim().ToUpperInvariant();
            query = query.Where(p => p.Estado == estadoNormalizado);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var termino = q.Trim().ToLower();
            query = query.Where(p => p.Nombre.ToLower().Contains(termino));
        }

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var total = await query.CountAsync(cancellationToken);
        Response.Headers["X-Total-Count"] = total.ToString();

        var productos = await query
            .OrderByDescending(p => p.CreadoEn)
            .ThenBy(p => p.ProductoId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var stockPorVariante = await ObtenerStockPorVarianteAsync(
            productos.SelectMany(p => p.Variantes).Select(v => v.VarianteId),
            cancellationToken);

        return Ok(productos.Select(p => ToDto(p, stockPorVariante)));
    }

    [HttpGet("{id:long}")]
    [AppAllowAnonymous]
    public async Task<ActionResult<ProductoResponseDto>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var producto = await ConsultaCompleta()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProductoId == id, cancellationToken);

        if (producto is null)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        var stockPorVariante = await ObtenerStockPorVarianteAsync(
            producto.Variantes.Select(v => v.VarianteId),
            cancellationToken);

        return Ok(ToDto(producto, stockPorVariante));
    }

    [HttpPost]
    public async Task<ActionResult<ProductoResponseDto>> Create(
        [FromBody] ProductoCreateDto input,
        CancellationToken cancellationToken)
    {
        var tiendaExiste = await _context.Tiendas
            .AnyAsync(t => t.TiendaId == input.TiendaId, cancellationToken);

        if (!tiendaExiste)
            return NotFound(new { mensaje = $"Tienda con ID {input.TiendaId} no encontrada." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarTienda(input.TiendaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para crear productos en esta tienda.");

        if (input.MarcaId.HasValue)
        {
            var marcaExiste = await _context.Marcas
                .AnyAsync(m => m.MarcaId == input.MarcaId.Value, cancellationToken);

            if (!marcaExiste)
                return NotFound(new { mensaje = $"Marca con ID {input.MarcaId.Value} no encontrada." });
        }

        var slug = input.Slug.Trim().ToLowerInvariant();

        var slugDuplicado = await _context.Productos
            .AnyAsync(p => p.TiendaId == input.TiendaId && p.Slug == slug, cancellationToken);

        if (slugDuplicado)
        {
            return Conflict(new
            {
                mensaje = $"Ya existe un producto con el slug '{slug}' en la tienda {input.TiendaId}."
            });
        }

        var producto = new Productos
        {
            TiendaId = input.TiendaId,
            MarcaId = input.MarcaId,
            Nombre = input.Nombre.Trim(),
            Slug = slug,
            DescripcionCorta = input.DescripcionCorta.Trim(),
            DescripcionLarga = Normalizar(input.DescripcionLarga),
            TipoProducto = input.TipoProducto,
            Estado = input.Estado
        };

        _context.Productos.Add(producto);
        await _context.SaveChangesAsync(cancellationToken);

        var creado = await ConsultaCompleta()
            .AsNoTracking()
            .FirstAsync(p => p.ProductoId == producto.ProductoId, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = producto.ProductoId },
            ToDto(creado, new Dictionary<long, int>()));
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ProductoResponseDto>> Update(
        long id,
        [FromBody] ProductoUpdateDto input,
        CancellationToken cancellationToken)
    {
        var producto = await _context.Productos
            .FirstOrDefaultAsync(p => p.ProductoId == id, cancellationToken);

        if (producto is null)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        if (!HttpContext.GetAuthUser()!.PuedeGestionarTienda(producto.TiendaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para modificar productos de otra tienda.");

        if (input.MarcaId.HasValue)
        {
            var marcaExiste = await _context.Marcas
                .AnyAsync(m => m.MarcaId == input.MarcaId.Value, cancellationToken);

            if (!marcaExiste)
                return NotFound(new { mensaje = $"Marca con ID {input.MarcaId.Value} no encontrada." });
        }

        var slug = input.Slug.Trim().ToLowerInvariant();

        var slugDuplicado = await _context.Productos
            .AnyAsync(p => p.TiendaId == producto.TiendaId
                && p.Slug == slug
                && p.ProductoId != id, cancellationToken);

        if (slugDuplicado)
        {
            return Conflict(new
            {
                mensaje = $"El slug '{slug}' ya está en uso por otro producto de la tienda {producto.TiendaId}."
            });
        }

        producto.MarcaId = input.MarcaId;
        producto.Nombre = input.Nombre.Trim();
        producto.Slug = slug;
        producto.DescripcionCorta = input.DescripcionCorta.Trim();
        producto.DescripcionLarga = Normalizar(input.DescripcionLarga);
        producto.TipoProducto = input.TipoProducto;
        producto.Estado = input.Estado;

        await _context.SaveChangesAsync(cancellationToken);

        var actualizado = await ConsultaCompleta()
            .AsNoTracking()
            .FirstAsync(p => p.ProductoId == id, cancellationToken);

        var stockPorVariante = await ObtenerStockPorVarianteAsync(
            actualizado.Variantes.Select(v => v.VarianteId),
            cancellationToken);

        return Ok(ToDto(actualizado, stockPorVariante));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var producto = await _context.Productos
            .FirstOrDefaultAsync(p => p.ProductoId == id, cancellationToken);

        if (producto is null)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        if (!HttpContext.GetAuthUser()!.PuedeGestionarTienda(producto.TiendaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para eliminar productos de otra tienda.");

        _context.Productos.Remove(producto);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el producto {id} porque sus variantes están referenciadas por otros registros (por ejemplo, pedidos)."
            });
        }

        return NoContent();
    }

    [HttpGet("{id:long}/categorias")]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<ProductoCategoriaResponseDto>>> GetCategorias(
        long id,
        CancellationToken cancellationToken)
    {
        var productoExiste = await _context.Productos
            .AnyAsync(p => p.ProductoId == id, cancellationToken);

        if (!productoExiste)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        var categorias = await _context.ProductosCategorias
            .AsNoTracking()
            .Where(pc => pc.ProductoId == id)
            .OrderByDescending(pc => pc.EsPrincipal)
            .ThenBy(pc => pc.Categoria.Nombre)
            .Select(pc => new ProductoCategoriaResponseDto
            {
                ProductoId = pc.ProductoId,
                CategoriaId = pc.CategoriaId,
                CategoriaNombre = pc.Categoria.Nombre,
                EsPrincipal = pc.EsPrincipal
            })
            .ToListAsync(cancellationToken);

        return Ok(categorias);
    }

    [HttpPost("{id:long}/categorias")]
    public async Task<ActionResult<ProductoCategoriaResponseDto>> AddCategoria(
        long id,
        [FromBody] ProductoCategoriaAsignarDto input,
        CancellationToken cancellationToken)
    {
        var productoTiendaId = await ObtenerTiendaDeProductoAsync(id, cancellationToken);
        if (!productoTiendaId.HasValue)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        if (!HttpContext.GetAuthUser()!.PuedeGestionarTienda(productoTiendaId.Value))
            return AuthHelper.ForbiddenResult("No tienes permiso para gestionar categorías de productos de otra tienda.");

        var categoria = await _context.Categorias
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoriaId == input.CategoriaId, cancellationToken);

        if (categoria is null)
            return NotFound(new { mensaje = $"Categoría con ID {input.CategoriaId} no encontrada." });

        var yaAsignada = await _context.ProductosCategorias
            .AnyAsync(pc => pc.ProductoId == id && pc.CategoriaId == input.CategoriaId, cancellationToken);

        if (yaAsignada)
        {
            return Conflict(new
            {
                mensaje = $"La categoría {input.CategoriaId} ya está asignada al producto {id}."
            });
        }

        if (input.EsPrincipal)
            await QuitarCategoriaPrincipalAsync(id, input.CategoriaId, cancellationToken);

        var nueva = new ProductosCategorias
        {
            ProductoId = id,
            CategoriaId = input.CategoriaId,
            EsPrincipal = input.EsPrincipal
        };

        _context.ProductosCategorias.Add(nueva);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetCategorias),
            new { id },
            ToCategoriaDto(nueva, categoria.Nombre));
    }

    [HttpPut("{id:long}/categorias/{categoriaId:int}")]
    public async Task<ActionResult<ProductoCategoriaResponseDto>> UpdateCategoria(
        long id,
        int categoriaId,
        [FromBody] ProductoCategoriaUpdateDto input,
        CancellationToken cancellationToken)
    {
        var productoTiendaId = await ObtenerTiendaDeProductoAsync(id, cancellationToken);
        if (!productoTiendaId.HasValue)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        if (!HttpContext.GetAuthUser()!.PuedeGestionarTienda(productoTiendaId.Value))
            return AuthHelper.ForbiddenResult("No tienes permiso para gestionar categorías de productos de otra tienda.");

        var asignacion = await _context.ProductosCategorias
            .Include(pc => pc.Categoria)
            .FirstOrDefaultAsync(
                pc => pc.ProductoId == id && pc.CategoriaId == categoriaId,
                cancellationToken);

        if (asignacion is null)
        {
            return NotFound(new
            {
                mensaje = $"La categoría {categoriaId} no está asignada al producto {id}."
            });
        }

        if (input.EsPrincipal)
            await QuitarCategoriaPrincipalAsync(id, categoriaId, cancellationToken);

        asignacion.EsPrincipal = input.EsPrincipal;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToCategoriaDto(asignacion, asignacion.Categoria.Nombre));
    }

    [HttpDelete("{id:long}/categorias/{categoriaId:int}")]
    public async Task<IActionResult> RemoveCategoria(
        long id,
        int categoriaId,
        CancellationToken cancellationToken)
    {
        var productoTiendaId = await ObtenerTiendaDeProductoAsync(id, cancellationToken);
        if (!productoTiendaId.HasValue)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        if (!HttpContext.GetAuthUser()!.PuedeGestionarTienda(productoTiendaId.Value))
            return AuthHelper.ForbiddenResult("No tienes permiso para gestionar categorías de productos de otra tienda.");

        var asignacion = await _context.ProductosCategorias
            .FirstOrDefaultAsync(
                pc => pc.ProductoId == id && pc.CategoriaId == categoriaId,
                cancellationToken);

        if (asignacion is null)
        {
            return NotFound(new
            {
                mensaje = $"La categoría {categoriaId} no está asignada al producto {id}."
            });
        }

        _context.ProductosCategorias.Remove(asignacion);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }


    [HttpGet("{id:long}/imagenes")]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<ProductoImagenResponseDto>>> GetImagenes(
        long id,
        CancellationToken cancellationToken)
    {
        var productoExiste = await _context.Productos
            .AnyAsync(p => p.ProductoId == id, cancellationToken);

        if (!productoExiste)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        var imagenes = await _context.ProductosImagenes
            .AsNoTracking()
            .Where(i => i.ProductoId == id)
            .OrderBy(i => i.Orden)
            .ThenBy(i => i.ImagenId)
            .ToListAsync(cancellationToken);

        return Ok(imagenes.Select(ToImagenDto));
    }

    [HttpPost("{id:long}/imagenes")]
    public async Task<ActionResult<ProductoImagenResponseDto>> AddImagen(
        long id,
        [FromBody] ProductoImagenCreateDto input,
        CancellationToken cancellationToken)
    {
        var productoTiendaId = await ObtenerTiendaDeProductoAsync(id, cancellationToken);
        if (!productoTiendaId.HasValue)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        if (!HttpContext.GetAuthUser()!.PuedeGestionarTienda(productoTiendaId.Value))
            return AuthHelper.ForbiddenResult("No tienes permiso para gestionar imágenes de productos de otra tienda.");

        var errorVariante = await ValidarVarianteAsync(id, input.VarianteId, cancellationToken);
        if (errorVariante is not null)
            return errorVariante;

        if (input.EsPortada)
            await QuitarPortadaAsync(id, 0, cancellationToken);

        var imagen = new ProductosImagenes
        {
            ProductoId = id,
            VarianteId = input.VarianteId,
            Url = input.Url.Trim(),
            TextoAlternativo = Normalizar(input.TextoAlternativo),
            Orden = input.Orden,
            EsPortada = input.EsPortada
        };

        _context.ProductosImagenes.Add(imagen);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetImagenes), new { id }, ToImagenDto(imagen));
    }

    [HttpPut("{id:long}/imagenes/{imagenId:long}")]
    public async Task<ActionResult<ProductoImagenResponseDto>> UpdateImagen(
        long id,
        long imagenId,
        [FromBody] ProductoImagenUpdateDto input,
        CancellationToken cancellationToken)
    {
        var productoTiendaId = await ObtenerTiendaDeProductoAsync(id, cancellationToken);
        if (!productoTiendaId.HasValue)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        if (!HttpContext.GetAuthUser()!.PuedeGestionarTienda(productoTiendaId.Value))
            return AuthHelper.ForbiddenResult("No tienes permiso para gestionar imágenes de productos de otra tienda.");

        var imagen = await _context.ProductosImagenes
            .FirstOrDefaultAsync(i => i.ImagenId == imagenId && i.ProductoId == id, cancellationToken);

        if (imagen is null)
            return NotFound(new { mensaje = $"Imagen {imagenId} no encontrada para el producto {id}." });

        var errorVariante = await ValidarVarianteAsync(id, input.VarianteId, cancellationToken);
        if (errorVariante is not null)
            return errorVariante;

        if (input.EsPortada)
            await QuitarPortadaAsync(id, imagenId, cancellationToken);

        imagen.VarianteId = input.VarianteId;
        imagen.Url = input.Url.Trim();
        imagen.TextoAlternativo = Normalizar(input.TextoAlternativo);
        imagen.Orden = input.Orden;
        imagen.EsPortada = input.EsPortada;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToImagenDto(imagen));
    }

    [HttpDelete("{id:long}/imagenes/{imagenId:long}")]
    public async Task<IActionResult> RemoveImagen(
        long id,
        long imagenId,
        CancellationToken cancellationToken)
    {
        var productoTiendaId = await ObtenerTiendaDeProductoAsync(id, cancellationToken);
        if (!productoTiendaId.HasValue)
            return NotFound(new { mensaje = $"Producto con ID {id} no encontrado." });

        if (!HttpContext.GetAuthUser()!.PuedeGestionarTienda(productoTiendaId.Value))
            return AuthHelper.ForbiddenResult("No tienes permiso para gestionar imágenes de productos de otra tienda.");

        var imagen = await _context.ProductosImagenes
            .FirstOrDefaultAsync(i => i.ImagenId == imagenId && i.ProductoId == id, cancellationToken);

        if (imagen is null)
            return NotFound(new { mensaje = $"Imagen {imagenId} no encontrada para el producto {id}." });

        _context.ProductosImagenes.Remove(imagen);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private Task<long?> ObtenerTiendaDeProductoAsync(long productoId, CancellationToken cancellationToken) =>
        _context.Productos
            .AsNoTracking()
            .Where(p => p.ProductoId == productoId)
            .Select(p => (long?)p.TiendaId)
            .FirstOrDefaultAsync(cancellationToken);

    private IQueryable<Productos> ConsultaCompleta() =>
        _context.Productos
            .Include(p => p.Tienda)
            .Include(p => p.Marca)
            .Include(p => p.ProductosCategorias)
                .ThenInclude(pc => pc.Categoria)
            .Include(p => p.ProductosImagenes)
            .Include(p => p.Variantes)
                .ThenInclude(v => v.VariantesAtributos)
                    .ThenInclude(va => va.Atributo)
            .AsSplitQuery();

    private async Task<Dictionary<long, int>> ObtenerStockPorVarianteAsync(
        IEnumerable<long> varianteIds,
        CancellationToken cancellationToken)
    {
        var ids = varianteIds.Distinct().ToList();
        if (ids.Count == 0)
            return [];

        return await _context.Inventarios
            .AsNoTracking()
            .Where(i => ids.Contains(i.VarianteId) && i.Almacen.Activo)
            .GroupBy(i => i.VarianteId)
            .Select(g => new { VarianteId = g.Key, Stock = g.Sum(i => i.StockDisponible) })
            .ToDictionaryAsync(x => x.VarianteId, x => x.Stock, cancellationToken);
    }

    private async Task QuitarCategoriaPrincipalAsync(
        long productoId,
        int exceptoCategoriaId,
        CancellationToken cancellationToken)
    {
        var principales = await _context.ProductosCategorias
            .Where(pc => pc.ProductoId == productoId
                && pc.EsPrincipal
                && pc.CategoriaId != exceptoCategoriaId)
            .ToListAsync(cancellationToken);

        foreach (var principal in principales)
            principal.EsPrincipal = false;
    }

    private async Task QuitarPortadaAsync(
        long productoId,
        long exceptoImagenId,
        CancellationToken cancellationToken)
    {
        var portadas = await _context.ProductosImagenes
            .Where(i => i.ProductoId == productoId
                && i.EsPortada
                && i.ImagenId != exceptoImagenId)
            .ToListAsync(cancellationToken);

        foreach (var portada in portadas)
            portada.EsPortada = false;
    }

    private async Task<ActionResult?> ValidarVarianteAsync(
        long productoId,
        long? varianteId,
        CancellationToken cancellationToken)
    {
        if (!varianteId.HasValue)
            return null;

        var pertenece = await _context.ProductosVariantes
            .AnyAsync(v => v.VarianteId == varianteId.Value && v.ProductoId == productoId, cancellationToken);

        if (!pertenece)
        {
            return BadRequest(new
            {
                mensaje = $"La variante {varianteId.Value} no existe o no pertenece al producto {productoId}."
            });
        }

        return null;
    }

    private static ProductoResponseDto ToDto(
        Productos p,
        IReadOnlyDictionary<long, int> stockPorVariante)
    {
        var imagenesOrdenadas = p.ProductosImagenes
            .OrderBy(i => i.Orden)
            .ThenBy(i => i.ImagenId)
            .ToList();

        var portadaUrl = (imagenesOrdenadas.FirstOrDefault(i => i.EsPortada)
            ?? imagenesOrdenadas.FirstOrDefault())?.Url;

        var variantesActivas = p.Variantes
            .Where(v => v.Activa)
            .OrderByDescending(v => v.EsDefault)
            .ThenBy(v => v.Precio)
            .ThenBy(v => v.VarianteId)
            .ToList();

        var varianteDefault = variantesActivas.FirstOrDefault(v => v.EsDefault)
            ?? variantesActivas.FirstOrDefault();

        var variantesDto = variantesActivas
            .Select(v => new ProductoVarianteResponseDto
            {
                VarianteId = v.VarianteId,
                ProductoId = v.ProductoId,
                Sku = v.Sku,
                CodigoBarras = v.CodigoBarras,
                Precio = v.Precio,
                PrecioComparacion = v.PrecioComparacion,
                PesoKg = v.PesoKg,
                EsDefault = v.EsDefault,
                Activa = v.Activa,
                StockDisponible = stockPorVariante.GetValueOrDefault(v.VarianteId, 0),
                Atributos = v.VariantesAtributos
                    .OrderBy(va => va.Atributo.Nombre)
                    .Select(va => new VarianteAtributoResponseDto
                    {
                        VarianteId = va.VarianteId,
                        AtributoId = va.AtributoId,
                        Valor = va.Valor,
                        AtributoNombre = va.Atributo.Nombre,
                        TipoDato = va.Atributo.TipoDato,
                        UnidadMedida = va.Atributo.UnidadMedida
                    })
                    .ToList()
            })
            .ToList();

        return new ProductoResponseDto
        {
            ProductoId = p.ProductoId,
            TiendaId = p.TiendaId,
            TiendaNombre = p.Tienda?.NombreTienda,
            TiendaSlug = p.Tienda?.Slug,
            MarcaId = p.MarcaId,
            MarcaNombre = p.Marca?.Nombre,
            Nombre = p.Nombre,
            Slug = p.Slug,
            DescripcionCorta = p.DescripcionCorta,
            DescripcionLarga = p.DescripcionLarga,
            TipoProducto = p.TipoProducto,
            Estado = p.Estado,
            ImagenPortadaUrl = portadaUrl,
            PrecioDesde = variantesActivas.Count > 0 ? variantesActivas.Min(v => v.Precio) : null,
            PrecioHasta = variantesActivas.Count > 0 ? variantesActivas.Max(v => v.Precio) : null,
            VarianteDefaultId = varianteDefault?.VarianteId,
            StockTotalDisponible = variantesDto.Sum(v => v.StockDisponible),
            CreadoEn = p.CreadoEn,
            Categorias = p.ProductosCategorias
                .OrderByDescending(pc => pc.EsPrincipal)
                .ThenBy(pc => pc.Categoria.Nombre)
                .Select(pc => ToCategoriaDto(pc, pc.Categoria.Nombre))
                .ToList(),
            Imagenes = imagenesOrdenadas
                .Select(ToImagenDto)
                .ToList(),
            Variantes = variantesDto
        };
    }

    private static ProductoCategoriaResponseDto ToCategoriaDto(ProductosCategorias pc, string categoriaNombre) => new()
    {
        ProductoId = pc.ProductoId,
        CategoriaId = pc.CategoriaId,
        CategoriaNombre = categoriaNombre,
        EsPrincipal = pc.EsPrincipal
    };

    private static ProductoImagenResponseDto ToImagenDto(ProductosImagenes i) => new()
    {
        ImagenId = i.ImagenId,
        ProductoId = i.ProductoId,
        VarianteId = i.VarianteId,
        Url = i.Url,
        TextoAlternativo = i.TextoAlternativo,
        Orden = i.Orden,
        EsPortada = i.EsPortada
    };

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}