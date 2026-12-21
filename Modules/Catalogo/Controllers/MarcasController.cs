using Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Modules.Catalogo.DTOs;
using Backend.Modules.Catalogo.Entities;
using Backend.Modules.UsuariosSeguridad.Services;

namespace Backend.Modules.Catalogo.Controllers;

[ApiController]
[Route("api/marcas")]
[AppAuthorize]
public class MarcasController : ControllerBase
{
    private readonly AppDbContext _context;

    public MarcasController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<MarcaResponseDto>>> GetAll(
        [FromQuery] bool? activa,
        CancellationToken cancellationToken)
    {
        var query = _context.Marcas
            .AsNoTracking()
            .AsQueryable();

        if (activa.HasValue)
            query = query.Where(m => m.Activa == activa.Value);

        var marcas = await query
            .OrderBy(m => m.Nombre)
            .ToListAsync(cancellationToken);

        return Ok(marcas.Select(ToDto));
    }

    [HttpGet("{id:int}")]
    [AppAllowAnonymous]
    public async Task<ActionResult<MarcaResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var marca = await _context.Marcas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.MarcaId == id, cancellationToken);

        if (marca is null)
            return NotFound(new { mensaje = $"Marca con ID {id} no encontrada." });

        return Ok(ToDto(marca));
    }

    [HttpPost]
    [AppAuthorize(RequiereVendedorOAdmin = true)]
    public async Task<ActionResult<MarcaResponseDto>> Create(
        [FromBody] MarcaCreateDto input,
        CancellationToken cancellationToken)
    {
        var nombre = input.Nombre.Trim();
        var slug = input.Slug.Trim().ToLowerInvariant();

        var nombreDuplicado = await _context.Marcas
            .AnyAsync(m => m.Nombre == nombre, cancellationToken);

        if (nombreDuplicado)
            return Conflict(new { mensaje = $"Ya existe una marca con el nombre '{nombre}'." });

        var slugDuplicado = await _context.Marcas
            .AnyAsync(m => m.Slug == slug, cancellationToken);

        if (slugDuplicado)
            return Conflict(new { mensaje = $"Ya existe una marca con el slug '{slug}'." });

        var marca = new Marcas
        {
            Nombre = nombre,
            Slug = slug,
            LogoUrl = Normalizar(input.LogoUrl),
            Activa = input.Activa
        };

        _context.Marcas.Add(marca);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = marca.MarcaId }, ToDto(marca));
    }

    [HttpPut("{id:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<ActionResult<MarcaResponseDto>> Update(
        int id,
        [FromBody] MarcaUpdateDto input,
        CancellationToken cancellationToken)
    {
        var marca = await _context.Marcas
            .FirstOrDefaultAsync(m => m.MarcaId == id, cancellationToken);

        if (marca is null)
            return NotFound(new { mensaje = $"Marca con ID {id} no encontrada." });

        var nombre = input.Nombre.Trim();
        var slug = input.Slug.Trim().ToLowerInvariant();

        var nombreDuplicado = await _context.Marcas
            .AnyAsync(m => m.Nombre == nombre && m.MarcaId != id, cancellationToken);

        if (nombreDuplicado)
            return Conflict(new { mensaje = $"El nombre '{nombre}' ya está en uso por otra marca." });

        var slugDuplicado = await _context.Marcas
            .AnyAsync(m => m.Slug == slug && m.MarcaId != id, cancellationToken);

        if (slugDuplicado)
            return Conflict(new { mensaje = $"El slug '{slug}' ya está en uso por otra marca." });

        marca.Nombre = nombre;
        marca.Slug = slug;
        marca.LogoUrl = Normalizar(input.LogoUrl);
        marca.Activa = input.Activa;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(marca));
    }

    [HttpDelete("{id:int}")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var marca = await _context.Marcas
            .FirstOrDefaultAsync(m => m.MarcaId == id, cancellationToken);

        if (marca is null)
            return NotFound(new { mensaje = $"Marca con ID {id} no encontrada." });

        _context.Marcas.Remove(marca);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar la marca {id} porque está referenciada por otros registros."
            });
        }

        return NoContent();
    }

    private static MarcaResponseDto ToDto(Marcas m) => new()
    {
        MarcaId = m.MarcaId,
        Nombre = m.Nombre,
        Slug = m.Slug,
        LogoUrl = m.LogoUrl,
        Activa = m.Activa
    };

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}