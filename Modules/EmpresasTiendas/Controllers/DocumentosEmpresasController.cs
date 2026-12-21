using Backend.Data;
using Backend.Modules.EmpresasTiendas.DTOs.DocumentosEmpresas;
using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.EmpresasTiendas.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:long}/documentos")]
[AppAuthorize]
public class DocumentosEmpresasController : ControllerBase
{
    private readonly AppDbContext _context;

    public DocumentosEmpresasController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DocumentoEmpresaResponseDto>>> GetAll(
        long empresaId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los documentos de esta empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        var documentos = await _context.DocumentosEmpresas
            .AsNoTracking()
            .Where(d => d.EmpresaId == empresaId)
            .Select(d => ToDto(d))
            .ToListAsync(cancellationToken);

        return Ok(documentos);
    }

    [HttpPost]
    public async Task<ActionResult<DocumentoEmpresaResponseDto>> Upload(
        long empresaId,
        DocumentoEmpresaCreateDto dto,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para subir documentos en esta empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        var documento = new DocumentoEmpresa
        {
            EmpresaId = empresaId,
            TipoDocumento = dto.TipoDocumento,
            UrlArchivo = dto.UrlArchivo
        };

        _context.DocumentosEmpresas.Add(documento);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(documento));
    }

    [HttpPatch("{documentoId:long}/revision")]
    [AppAuthorize(SoloAdminPlataforma = true)]
    public async Task<IActionResult> Revisar(
        long empresaId,
        long documentoId,
        DocumentoEmpresaRevisionDto dto,
        CancellationToken cancellationToken)
    {
        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        var documento = await _context.DocumentosEmpresas
            .FirstOrDefaultAsync(
                d => d.DocumentoId == documentoId && d.EmpresaId == empresaId,
                cancellationToken);

        if (documento is null)
            return NotFound(new { mensaje = $"Documento {documentoId} no encontrado en la empresa {empresaId}." });

        var currentUser = HttpContext.GetAuthUser()!;
        if (!await _context.Usuarios.AnyAsync(u => u.UsuarioId == currentUser.UsuarioId, cancellationToken))
            return NotFound(new { mensaje = $"Usuario revisor {currentUser.UsuarioId} no encontrado." });

        documento.EstadoRevision = dto.EstadoRevision;
        documento.Observaciones = dto.Observaciones;
        documento.RevisadoPor = currentUser.UsuarioId;

        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(documento));
    }

    private static DocumentoEmpresaResponseDto ToDto(DocumentoEmpresa d) => new()
    {
        DocumentoId = d.DocumentoId,
        EmpresaId = d.EmpresaId,
        TipoDocumento = d.TipoDocumento,
        UrlArchivo = d.UrlArchivo,
        EstadoRevision = d.EstadoRevision,
        Observaciones = d.Observaciones,
        RevisadoPor = d.RevisadoPor,
        SubidoEn = d.SubidoEn
    };
}
