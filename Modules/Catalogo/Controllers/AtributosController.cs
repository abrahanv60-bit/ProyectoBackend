using Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Modules.Catalogo.DTOs;
using Backend.Modules.Catalogo.Entities;
using Backend.Modules.UsuariosSeguridad.Services;

namespace Backend.Modules.Catalogo.Controllers;

[ApiController]
[Route("api/atributos")]
[AppAuthorize(SoloAdminPlataforma = true)]
public class AtributosController : ControllerBase
{
    private static readonly HashSet<string> TiposDatoPermitidos = ["TEXTO", "NUMERO", "COLOR_HEX"];
    private readonly AppDbContext _context;

    public AtributosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<AtributoResponseDto>>> GetAll(
        [FromQuery] string? tipoDato,
        CancellationToken cancellationToken)
    {
        var query = _context.Atributos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(tipoDato))
            query = query.Where(a => a.TipoDato == tipoDato);

        var atributos = await query
            .OrderBy(a => a.Nombre)
            .Select(a => new AtributoResponseDto
            {
                AtributoId = a.AtributoId,
                Nombre = a.Nombre,
                TipoDato = a.TipoDato,
                UnidadMedida = a.UnidadMedida
            })
            .ToListAsync(cancellationToken);

        return Ok(atributos);
    }

    [HttpGet("{id:int}")]
    [AppAllowAnonymous]
    public async Task<ActionResult<AtributoResponseDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var atributo = await _context.Atributos
            .AsNoTracking()
            .Where(a => a.AtributoId == id)
            .Select(a => new AtributoResponseDto
            {
                AtributoId = a.AtributoId,
                Nombre = a.Nombre,
                TipoDato = a.TipoDato,
                UnidadMedida = a.UnidadMedida
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (atributo is null)
            return NotFound(new { mensaje = $"Atributo con ID {id} no encontrado." });

        return Ok(atributo);
    }

    [HttpPost]
    public async Task<ActionResult<AtributoResponseDto>> Create(
        [FromBody] AtributoCreateDto input,
        CancellationToken cancellationToken)
    {
        if (!TiposDatoPermitidos.Contains(input.TipoDato))
        {
            return BadRequest(new
            {
                mensaje = "tipo_dato inválido. Valores permitidos: TEXTO, NUMERO, COLOR_HEX."
            });
        }

        var nombre = input.Nombre.Trim();

        var nombreExiste = await _context.Atributos
            .AnyAsync(a => a.Nombre == nombre, cancellationToken);

        if (nombreExiste)
            return Conflict(new { mensaje = $"Ya existe un atributo con el nombre '{nombre}'." });

        var atributo = new Atributo
        {
            Nombre = nombre,
            TipoDato = input.TipoDato,
            UnidadMedida = Normalizar(input.UnidadMedida)
        };

        _context.Atributos.Add(atributo);
        await _context.SaveChangesAsync(cancellationToken);

        var response = ToDto(atributo);
        return CreatedAtAction(nameof(GetById), new { id = atributo.AtributoId }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AtributoResponseDto>> Update(
        int id,
        [FromBody] AtributoUpdateDto input,
        CancellationToken cancellationToken)
    {
        var atributo = await _context.Atributos
            .FirstOrDefaultAsync(a => a.AtributoId == id, cancellationToken);

        if (atributo is null)
            return NotFound(new { mensaje = $"Atributo con ID {id} no encontrado." });

        if (!TiposDatoPermitidos.Contains(input.TipoDato))
        {
            return BadRequest(new
            {
                mensaje = "tipo_dato inválido. Valores permitidos: TEXTO, NUMERO, COLOR_HEX."
            });
        }

        var nombre = input.Nombre.Trim();

        var nombreDuplicado = await _context.Atributos
            .AnyAsync(a => a.Nombre == nombre && a.AtributoId != id, cancellationToken);

        if (nombreDuplicado)
            return Conflict(new { mensaje = $"El nombre '{nombre}' ya está en uso por otro atributo." });

        atributo.Nombre = nombre;
        atributo.TipoDato = input.TipoDato;
        atributo.UnidadMedida = Normalizar(input.UnidadMedida);

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(atributo));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var atributo = await _context.Atributos
            .FirstOrDefaultAsync(a => a.AtributoId == id, cancellationToken);

        if (atributo is null)
            return NotFound(new { mensaje = $"Atributo con ID {id} no encontrado." });

        var enUso = await _context.VariantesAtributos
            .AnyAsync(va => va.AtributoId == id, cancellationToken);

        if (enUso)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el atributo {id} porque está asignado a una o más variantes."
            });
        }

        _context.Atributos.Remove(atributo);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Conflict(new
            {
                mensaje = $"No se puede eliminar el atributo {id} por restricción de llave foránea en variantes_atributos."
            });
        }

        return NoContent();
    }

    private static AtributoResponseDto ToDto(Atributo a) => new()
    {
        AtributoId = a.AtributoId,
        Nombre = a.Nombre,
        TipoDato = a.TipoDato,
        UnidadMedida = a.UnidadMedida
    };

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
