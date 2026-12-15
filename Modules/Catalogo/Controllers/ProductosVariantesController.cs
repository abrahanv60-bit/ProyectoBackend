using Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Modules.Catalogo.DTOs;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.Catalogo.Controllers;

[ApiController]
[Route("api/productos-variantes")]
public class ProductosVariantesController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProductosVariantesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductoVarianteResponseDto>>> GetAll(
        [FromQuery] int? productoId,
        [FromQuery] bool? activa,
        CancellationToken cancellationToken)
    {
        var query = _context.ProductosVariantes
            .AsNoTracking()
            .Include(v => v.VariantesAtributos)
                .ThenInclude(va => va.Atributo)
            .AsQueryable();

        if (productoId.HasValue)
            query = query.Where(v => v.ProductoId == productoId.Value);

        if (activa.HasValue)
            query = query.Where(v => v.Activa == activa.Value);

        var variantes = await query
            .OrderBy(v => v.Sku)
            .ToListAsync(cancellationToken);

        return Ok(variantes.Select(ToDto));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ProductoVarianteResponseDto>> GetById(
        long id,
        CancellationToken cancellationToken)
    {
        var variante = await _context.ProductosVariantes
            .AsNoTracking()
            .Include(v => v.VariantesAtributos)
                .ThenInclude(va => va.Atributo)
            .FirstOrDefaultAsync(v => v.VarianteId == id, cancellationToken);

        if (variante is null)
            return NotFound(new { mensaje = $"Variante con ID {id} no encontrada." });

        return Ok(ToDto(variante));
    }

    [HttpPost]
    public async Task<ActionResult<ProductoVarianteResponseDto>> Create(
        [FromBody] ProductoVarianteCreateDto input,
        CancellationToken cancellationToken)
    {
        var productoExiste = await _context.Set<Productos>()
            .AnyAsync(p => p.ProductoId == input.ProductoId, cancellationToken);

        if (!productoExiste)
            return NotFound(new { mensaje = $"Producto con ID {input.ProductoId} no encontrado." });

        var sku = input.Sku.Trim();

        var skuDuplicado = await _context.ProductosVariantes
            .AnyAsync(v => v.ProductoId == input.ProductoId && v.Sku == sku, cancellationToken);

        if (skuDuplicado)
            return Conflict(new
            {
                mensaje = $"Ya existe una variante con el SKU '{sku}' para el producto {input.ProductoId}."
            });

        var variante = new ProductoVariante
        {
            ProductoId = input.ProductoId,
            Sku = sku,
            CodigoBarras = Normalizar(input.CodigoBarras),
            Precio = input.Precio,
            PrecioComparacion = input.PrecioComparacion,
            PesoKg = input.PesoKg,
            EsDefault = input.EsDefault,
            Activa = input.Activa
        };

        _context.ProductosVariantes.Add(variante);
        await _context.SaveChangesAsync(cancellationToken);

        var response = ToDto(variante);
        return CreatedAtAction(nameof(GetById), new { id = variante.VarianteId }, response);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ProductoVarianteResponseDto>> Update(
        long id,
        [FromBody] ProductoVarianteUpdateDto input,
        CancellationToken cancellationToken)
    {
        var variante = await _context.ProductosVariantes
            .FirstOrDefaultAsync(v => v.VarianteId == id, cancellationToken);

        if (variante is null)
            return NotFound(new { mensaje = $"Variante con ID {id} no encontrada." });

        var sku = input.Sku.Trim();

        var skuDuplicado = await _context.ProductosVariantes
            .AnyAsync(v => v.ProductoId == variante.ProductoId
                && v.Sku == sku
                && v.VarianteId != id, cancellationToken);

        if (skuDuplicado)
            return Conflict(new
            {
                mensaje = $"El SKU '{sku}' ya está en uso por otra variante del producto {variante.ProductoId}."
            });

        variante.Sku = sku;
        variante.CodigoBarras = Normalizar(input.CodigoBarras);
        variante.Precio = input.Precio;
        variante.PrecioComparacion = input.PrecioComparacion;
        variante.PesoKg = input.PesoKg;
        variante.EsDefault = input.EsDefault;
        variante.Activa = input.Activa;

        await _context.SaveChangesAsync(cancellationToken);

        var actualizada = await _context.ProductosVariantes
            .AsNoTracking()
            .Include(v => v.VariantesAtributos)
                .ThenInclude(va => va.Atributo)
            .FirstAsync(v => v.VarianteId == id, cancellationToken);

        return Ok(ToDto(actualizada));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var variante = await _context.ProductosVariantes
            .FirstOrDefaultAsync(v => v.VarianteId == id, cancellationToken);

        if (variante is null)
            return NotFound(new { mensaje = $"Variante con ID {id} no encontrada." });

        _context.ProductosVariantes.Remove(variante);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar la variante {id} porque está referenciada por otros registros."
            });
        }

        return NoContent();
    }

    [HttpGet("{id:long}/atributos")]
    public async Task<ActionResult<IEnumerable<VarianteAtributoResponseDto>>> GetAtributos(
        long id,
        CancellationToken cancellationToken)
    {
        var varianteExiste = await _context.ProductosVariantes
            .AnyAsync(v => v.VarianteId == id, cancellationToken);

        if (!varianteExiste)
            return NotFound(new { mensaje = $"Variante con ID {id} no encontrada." });

        var atributos = await _context.VariantesAtributos
            .AsNoTracking()
            .Where(va => va.VarianteId == id)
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
            .ToListAsync(cancellationToken);

        return Ok(atributos);
    }

    [HttpPost("{id:long}/atributos")]
    public async Task<ActionResult<VarianteAtributoResponseDto>> AddAtributo(
        long id,
        [FromBody] VarianteAtributoAsignarDto input,
        CancellationToken cancellationToken)
    {
        return await CrearOActualizarAtributo(
            id,
            input.AtributoId,
            input.Valor,
            permitirActualizacion: false,
            cancellationToken);
    }

    [HttpPut("{id:long}/atributos/{atributoId:int}")]
    public async Task<ActionResult<VarianteAtributoResponseDto>> UpdateAtributo(
        long id,
        int atributoId,
        [FromBody] VarianteAtributoUpdateDto input,
        CancellationToken cancellationToken)
    {
        return await CrearOActualizarAtributo(
            id,
            atributoId,
            input.Valor,
            permitirActualizacion: true,
            cancellationToken);
    }

    [HttpDelete("{id:long}/atributos/{atributoId:int}")]
    public async Task<IActionResult> RemoveAtributo(
        long id,
        int atributoId,
        CancellationToken cancellationToken)
    {
        var varianteAtributo = await _context.VariantesAtributos
            .FirstOrDefaultAsync(va => va.VarianteId == id && va.AtributoId == atributoId, cancellationToken);

        if (varianteAtributo is null)
        {
            return NotFound(new
            {
                mensaje = $"El atributo {atributoId} no está asignado a la variante {id}."
            });
        }

        _context.VariantesAtributos.Remove(varianteAtributo);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private async Task<ActionResult<VarianteAtributoResponseDto>> CrearOActualizarAtributo(
        long varianteId,
        int atributoId,
        string valor,
        bool permitirActualizacion,
        CancellationToken cancellationToken)
    {
        var varianteExiste = await _context.ProductosVariantes
            .AnyAsync(v => v.VarianteId == varianteId, cancellationToken);

        if (!varianteExiste)
            return NotFound(new { mensaje = $"Variante con ID {varianteId} no encontrada." });

        var atributo = await _context.Atributos
            .FirstOrDefaultAsync(a => a.AtributoId == atributoId, cancellationToken);

        if (atributo is null)
            return NotFound(new { mensaje = $"Atributo con ID {atributoId} no encontrado." });

        var existente = await _context.VariantesAtributos
            .FirstOrDefaultAsync(
                va => va.VarianteId == varianteId && va.AtributoId == atributoId,
                cancellationToken);

        if (existente is not null)
        {
            if (!permitirActualizacion)
            {
                return Conflict(new
                {
                    mensaje = $"El atributo {atributoId} ya está asignado a la variante {varianteId}."
                });
            }

            existente.Valor = valor.Trim();
            await _context.SaveChangesAsync(cancellationToken);

            return Ok(ToDto(existente, atributo));
        }

        var nuevo = new VariantesAtributo
        {
            VarianteId = varianteId,
            AtributoId = atributoId,
            Valor = valor.Trim()
        };

        _context.VariantesAtributos.Add(nuevo);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetAtributos),
            new { id = varianteId },
            ToDto(nuevo, atributo));
    }

    private static ProductoVarianteResponseDto ToDto(ProductoVariante v) => new()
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
        Atributos = v.VariantesAtributos
            .OrderBy(va => va.Atributo.Nombre)
            .Select(va => ToDto(va, va.Atributo))
            .ToList()
    };

    private static VarianteAtributoResponseDto ToDto(VariantesAtributo va, Atributo atributo) => new()
    {
        VarianteId = va.VarianteId,
        AtributoId = va.AtributoId,
        Valor = va.Valor,
        AtributoNombre = atributo.Nombre,
        TipoDato = atributo.TipoDato,
        UnidadMedida = atributo.UnidadMedida
    };

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
