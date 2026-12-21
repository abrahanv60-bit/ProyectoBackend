using Backend.Data;
using Backend.Modules.EmpresasTiendas.DTOs.Empresas;
using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.EmpresasTiendas.Controllers;

[ApiController]
[Route("api/empresas")]
[AppAuthorize]
public class EmpresasController : ControllerBase
{
    private readonly AppDbContext _context;

    public EmpresasController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmpresaResponseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        var query = _context.Empresas.AsNoTracking();

        if (!currentUser.EsAdminPlataforma)
            query = query.Where(e => currentUser.EmpresasIds.Contains(e.EmpresaId));

        var empresas = await query
            .Select(e => ToDto(e))
            .ToListAsync(cancellationToken);

        return Ok(empresas);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<EmpresaResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(id))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar esta empresa.");

        var empresa = await _context.Empresas
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmpresaId == id, cancellationToken);

        if (empresa is null) return NotFound();

        return Ok(ToDto(empresa));
    }

    [HttpPost]
    public async Task<ActionResult<EmpresaResponseDto>> Create(EmpresaCreateDto dto, CancellationToken cancellationToken)
    {
        var yaExiste = await _context.Empresas
            .AnyAsync(e => e.IdentificacionFiscal == dto.IdentificacionFiscal, cancellationToken);

        if (yaExiste)
            return Conflict(new { mensaje = $"Ya existe una empresa registrada con la identificación fiscal '{dto.IdentificacionFiscal}'." });

        var empresa = new Empresa
        {
            RazonSocial = dto.RazonSocial,
            NombreComercial = dto.NombreComercial,
            IdentificacionFiscal = dto.IdentificacionFiscal,
            EmailCorporativo = dto.EmailCorporativo,
            TelefonoCorporativo = dto.TelefonoCorporativo
        };

        _context.Empresas.Add(empresa);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = empresa.EmpresaId }, ToDto(empresa));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, EmpresaUpdateDto dto, CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(id))
            return AuthHelper.ForbiddenResult("No tienes permiso para modificar esta empresa.");

        var empresa = await _context.Empresas.FindAsync([id], cancellationToken);
        if (empresa is null) return NotFound();

        empresa.RazonSocial = dto.RazonSocial;
        empresa.NombreComercial = dto.NombreComercial;
        empresa.EmailCorporativo = dto.EmailCorporativo;
        empresa.TelefonoCorporativo = dto.TelefonoCorporativo;

        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:long}/verificacion")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<IActionResult> CambiarEstadoVerificacion(
        long id,
        EmpresaVerificacionDto dto,
        CancellationToken cancellationToken)
    {
        var empresa = await _context.Empresas.FindAsync([id], cancellationToken);
        if (empresa is null) return NotFound();

        empresa.EstadoVerificacion = dto.EstadoVerificacion;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(empresa));
    }

    [HttpPatch("{id:long}/comision")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<IActionResult> CambiarComision(
        long id,
        EmpresaComisionDto dto,
        CancellationToken cancellationToken)
    {
        var empresa = await _context.Empresas.FindAsync([id], cancellationToken);
        if (empresa is null) return NotFound();

        empresa.TasaComisionBase = dto.TasaComisionBase;
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(empresa));
    }

    private static EmpresaResponseDto ToDto(Empresa e) => new()
    {
        EmpresaId = e.EmpresaId,
        RazonSocial = e.RazonSocial,
        NombreComercial = e.NombreComercial,
        IdentificacionFiscal = e.IdentificacionFiscal,
        EmailCorporativo = e.EmailCorporativo,
        TelefonoCorporativo = e.TelefonoCorporativo,
        EstadoVerificacion = e.EstadoVerificacion,
        TasaComisionBase = e.TasaComisionBase,
        CreadoEn = e.CreadoEn
    };
}
