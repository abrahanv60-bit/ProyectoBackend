using Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Modules.Catalogo.DTOs;
using Backend.Modules.Catalogo.Entities;
using Backend.Modules.UsuariosSeguridad.Services;

namespace Backend.Modules.Catalogo.Controllers;

[ApiController]
[Route("api/categorias")]
[AppAuthorize(SoloAdminPlataforma = true)]
public class CategoriasController : ControllerBase
{
    private readonly AppDbContext _context;

    public CategoriasController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<CategoriaResponseDto>>> GetAll(
        [FromQuery] bool? activa,
        [FromQuery] int? padreId,
        [FromQuery] bool soloRaiz,
        CancellationToken cancellationToken)
    {
        var query = _context.Categorias
            .AsNoTracking()
            .AsQueryable();

        if (activa.HasValue)
            query = query.Where(c => c.Activa == activa.Value);

        if (soloRaiz)
            query = query.Where(c => c.CategoriaPadreId == null);
        else if (padreId.HasValue)
            query = query.Where(c => c.CategoriaPadreId == padreId.Value);

        var categorias = await query
            .OrderBy(c => c.Nivel)
            .ThenBy(c => c.Nombre)
            .ToListAsync(cancellationToken);

        return Ok(categorias.Select(ToDto));
    }

    [HttpGet("arbol")]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<CategoriaArbolDto>>> GetArbol(
        [FromQuery] bool soloActivas,
        CancellationToken cancellationToken)
    {
        var query = _context.Categorias
            .AsNoTracking()
            .AsQueryable();

        if (soloActivas)
            query = query.Where(c => c.Activa);

        var categorias = await query
            .OrderBy(c => c.Nivel)
            .ThenBy(c => c.Nombre)
            .ToListAsync(cancellationToken);

        var nodos = categorias.ToDictionary(c => c.CategoriaId, ToArbolDto);
        var raices = new List<CategoriaArbolDto>();

        foreach (var categoria in categorias)
        {
            var nodo = nodos[categoria.CategoriaId];

            if (!categoria.CategoriaPadreId.HasValue)
            {
                raices.Add(nodo);
            }
            else if (nodos.TryGetValue(categoria.CategoriaPadreId.Value, out var padre))
            {
                padre.Subcategorias.Add(nodo);
            }
        }

        return Ok(raices);
    }

    [HttpGet("{id:int}")]
    [AppAllowAnonymous]
    public async Task<ActionResult<CategoriaResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var categoria = await _context.Categorias
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CategoriaId == id, cancellationToken);

        if (categoria is null)
            return NotFound(new { mensaje = $"Categoría con ID {id} no encontrada." });

        return Ok(ToDto(categoria));
    }

    [HttpPost]
    public async Task<ActionResult<CategoriaResponseDto>> Create(
        [FromBody] CategoriaCreateDto input,
        CancellationToken cancellationToken)
    {
        var slug = input.Slug.Trim().ToLowerInvariant();

        var slugDuplicado = await _context.Categorias
            .AnyAsync(c => c.Slug == slug, cancellationToken);

        if (slugDuplicado)
            return Conflict(new { mensaje = $"Ya existe una categoría con el slug '{slug}'." });

        short nivel = 1;

        if (input.CategoriaPadreId.HasValue)
        {
            var padre = await _context.Categorias
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CategoriaId == input.CategoriaPadreId.Value, cancellationToken);

            if (padre is null)
            {
                return NotFound(new
                {
                    mensaje = $"Categoría padre con ID {input.CategoriaPadreId.Value} no encontrada."
                });
            }

            nivel = (short)(padre.Nivel + 1);
        }

        var categoria = new Categorias
        {
            CategoriaPadreId = input.CategoriaPadreId,
            Nombre = input.Nombre.Trim(),
            Slug = slug,
            Nivel = nivel,
            Activa = input.Activa
        };

        _context.Categorias.Add(categoria);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = categoria.CategoriaId }, ToDto(categoria));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoriaResponseDto>> Update(
        int id,
        [FromBody] CategoriaUpdateDto input,
        CancellationToken cancellationToken)
    {
        var categoria = await _context.Categorias
            .FirstOrDefaultAsync(c => c.CategoriaId == id, cancellationToken);

        if (categoria is null)
            return NotFound(new { mensaje = $"Categoría con ID {id} no encontrada." });

        var slug = input.Slug.Trim().ToLowerInvariant();

        var slugDuplicado = await _context.Categorias
            .AnyAsync(c => c.Slug == slug && c.CategoriaId != id, cancellationToken);

        if (slugDuplicado)
            return Conflict(new { mensaje = $"El slug '{slug}' ya está en uso por otra categoría." });

        categoria.Nombre = input.Nombre.Trim();
        categoria.Slug = slug;
        categoria.Activa = input.Activa;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(categoria));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var categoria = await _context.Categorias
            .FirstOrDefaultAsync(c => c.CategoriaId == id, cancellationToken);

        if (categoria is null)
            return NotFound(new { mensaje = $"Categoría con ID {id} no encontrada." });

        var tieneSubcategorias = await _context.Categorias
            .AnyAsync(c => c.CategoriaPadreId == id, cancellationToken);

        if (tieneSubcategorias)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar la categoría {id} porque tiene subcategorías."
            });
        }

        _context.Categorias.Remove(categoria);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar la categoría {id} porque está asignada a productos."
            });
        }

        return NoContent();
    }

    private static CategoriaResponseDto ToDto(Categorias c) => new()
    {
        CategoriaId = c.CategoriaId,
        CategoriaPadreId = c.CategoriaPadreId,
        Nombre = c.Nombre,
        Slug = c.Slug,
        Nivel = c.Nivel,
        Activa = c.Activa
    };

    private static CategoriaArbolDto ToArbolDto(Categorias c) => new()
    {
        CategoriaId = c.CategoriaId,
        Nombre = c.Nombre,
        Slug = c.Slug,
        Nivel = c.Nivel,
        Activa = c.Activa
    };
}