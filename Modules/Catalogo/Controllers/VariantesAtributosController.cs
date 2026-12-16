using Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Modules.Catalogo.DTOs;
using Backend.Modules.Catalogo.Entities;

namespace Backend.Modules.Catalogo.Controllers;

[ApiController]
[Route("api/variantes-atributos")]
public class VariantesAtributosController : ControllerBase
{
    private readonly AppDbContext _context;

    public VariantesAtributosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<VarianteAtributoResponseDto>>> GetAll(
        [FromQuery] long? varianteId,
        [FromQuery] int? atributoId,
        CancellationToken cancellationToken)
    {
        var query = _context.VariantesAtributos.AsNoTracking();

        if (varianteId.HasValue)
            query = query.Where(va => va.VarianteId == varianteId.Value);

        if (atributoId.HasValue)
            query = query.Where(va => va.AtributoId == atributoId.Value);

        var valores = await query
            .OrderBy(va => va.VarianteId)
            .ThenBy(va => va.Atributo.Nombre)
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

        return Ok(valores);
    }

    [HttpGet("{varianteId:long}/{atributoId:int}")]
    public async Task<ActionResult<VarianteAtributoResponseDto>> GetById(
        long varianteId,
        int atributoId,
        CancellationToken cancellationToken)
    {
        var valor = await _context.VariantesAtributos
            .AsNoTracking()
            .Where(va => va.VarianteId == varianteId && va.AtributoId == atributoId)
            .Select(va => new VarianteAtributoResponseDto
            {
                VarianteId = va.VarianteId,
                AtributoId = va.AtributoId,
                Valor = va.Valor,
                AtributoNombre = va.Atributo.Nombre,
                TipoDato = va.Atributo.TipoDato,
                UnidadMedida = va.Atributo.UnidadMedida
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (valor is null)
        {
            return NotFound(new
            {
                mensaje = $"El atributo {atributoId} no está asignado a la variante {varianteId}."
            });
        }

        return Ok(valor);
    }

    [HttpPost]
    public async Task<ActionResult<VarianteAtributoResponseDto>> Create(
        [FromBody] VarianteAtributoCreateDto input,
        CancellationToken cancellationToken)
    {
        var varianteExiste = await _context.ProductosVariantes
            .AnyAsync(v => v.VarianteId == input.VarianteId, cancellationToken);

        if (!varianteExiste)
            return NotFound(new { mensaje = $"Variante con ID {input.VarianteId} no encontrada." });

        var atributo = await _context.Atributos
            .FirstOrDefaultAsync(a => a.AtributoId == input.AtributoId, cancellationToken);

        if (atributo is null)
            return NotFound(new { mensaje = $"Atributo con ID {input.AtributoId} no encontrado." });

        var yaExiste = await _context.VariantesAtributos
            .AnyAsync(
                va => va.VarianteId == input.VarianteId && va.AtributoId == input.AtributoId,
                cancellationToken);

        if (yaExiste)
        {
            return Conflict(new
            {
                mensaje = $"El atributo {input.AtributoId} ya está asignado a la variante {input.VarianteId}."
            });
        }

        var valor = new VariantesAtributo
        {
            VarianteId = input.VarianteId,
            AtributoId = input.AtributoId,
            Valor = input.Valor.Trim()
        };

        _context.VariantesAtributos.Add(valor);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { varianteId = valor.VarianteId, atributoId = valor.AtributoId },
            ToDto(valor, atributo));
    }

    [HttpPut("{varianteId:long}/{atributoId:int}")]
    public async Task<ActionResult<VarianteAtributoResponseDto>> Update(
        long varianteId,
        int atributoId,
        [FromBody] VarianteAtributoUpdateDto input,
        CancellationToken cancellationToken)
    {
        var valor = await _context.VariantesAtributos
            .Include(va => va.Atributo)
            .FirstOrDefaultAsync(
                va => va.VarianteId == varianteId && va.AtributoId == atributoId,
                cancellationToken);

        if (valor is null)
        {
            return NotFound(new
            {
                mensaje = $"El atributo {atributoId} no está asignado a la variante {varianteId}."
            });
        }

        valor.Valor = input.Valor.Trim();
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(valor, valor.Atributo));
    }

    [HttpDelete("{varianteId:long}/{atributoId:int}")]
    public async Task<IActionResult> Delete(
        long varianteId,
        int atributoId,
        CancellationToken cancellationToken)
    {
        var valor = await _context.VariantesAtributos
            .FirstOrDefaultAsync(
                va => va.VarianteId == varianteId && va.AtributoId == atributoId,
                cancellationToken);

        if (valor is null)
        {
            return NotFound(new
            {
                mensaje = $"El atributo {atributoId} no está asignado a la variante {varianteId}."
            });
        }

        _context.VariantesAtributos.Remove(valor);
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private static VarianteAtributoResponseDto ToDto(VariantesAtributo va, Atributo atributo) => new()
    {
        VarianteId = va.VarianteId,
        AtributoId = va.AtributoId,
        Valor = va.Valor,
        AtributoNombre = atributo.Nombre,
        TipoDato = atributo.TipoDato,
        UnidadMedida = atributo.UnidadMedida
    };
}
