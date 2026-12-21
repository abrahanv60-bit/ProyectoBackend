using Backend.Data;
using Backend.Modules.EmpresasTiendas.DTOs.EmpresasUsuarios;
using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.EmpresasTiendas.Controllers;

[ApiController]
[Route("api/empresas/{empresaId:long}/usuarios")]
[AppAuthorize]
public class EmpresasUsuariosController : ControllerBase
{
    private readonly AppDbContext _context;

    public EmpresasUsuariosController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EmpresaUsuarioResponseDto>>> GetAll(
        long empresaId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para consultar los miembros de esta empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        var miembros = await _context.EmpresasUsuarios
            .AsNoTracking()
            .Where(eu => eu.EmpresaId == empresaId)
            .Select(eu => ToDto(eu))
            .ToListAsync(cancellationToken);

        return Ok(miembros);
    }

    [HttpPost]
    public async Task<ActionResult<EmpresaUsuarioResponseDto>> Add(
        long empresaId,
        EmpresaUsuarioCreateDto dto,
        CancellationToken cancellationToken)
    {
        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == empresaId, cancellationToken))
            return NotFound(new { mensaje = $"No existe la empresa {empresaId}." });

        var currentUser = HttpContext.GetAuthUser()!;
        var tieneMiembros = await _context.EmpresasUsuarios
            .AnyAsync(eu => eu.EmpresaId == empresaId, cancellationToken);

        var esBootstrapPropietario = !tieneMiembros && dto.UsuarioId == currentUser.UsuarioId;
        if (!currentUser.PuedeGestionarEmpresa(empresaId) && !esBootstrapPropietario)
            return AuthHelper.ForbiddenResult("No tienes permiso para vincular usuarios a esta empresa.");

        var usuarioExiste = await _context.Usuarios
            .AnyAsync(u => u.UsuarioId == dto.UsuarioId, cancellationToken);
        if (!usuarioExiste)
            return NotFound(new { mensaje = $"No existe el usuario {dto.UsuarioId}." });

        var rol = await _context.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RolId == dto.RolId, cancellationToken);
        if (rol is null)
            return NotFound(new { mensaje = $"No existe el rol {dto.RolId}." });

        // Bloqueo estricto contra escalación de privilegios: prohibido asignar roles PLATAFORMA en empresas
        if (!string.Equals(rol.Ambito, "EMPRESA", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                mensaje = $"El rol '{rol.Nombre}' tiene ámbito '{rol.Ambito}'. Solo se pueden asignar roles de ámbito 'EMPRESA' dentro de una empresa."
            });
        }

        var yaMiembro = await _context.EmpresasUsuarios
            .AnyAsync(eu => eu.EmpresaId == empresaId && eu.UsuarioId == dto.UsuarioId, cancellationToken);

        if (yaMiembro)
            return Conflict(new { mensaje = "Este usuario ya pertenece a esta empresa." });

        var empresaUsuario = new EmpresaUsuario
        {
            EmpresaId = empresaId,
            UsuarioId = dto.UsuarioId,
            RolId = dto.RolId
        };

        _context.EmpresasUsuarios.Add(empresaUsuario);
        await _context.SaveChangesAsync(cancellationToken);

        return Ok(ToDto(empresaUsuario));
    }

    [HttpPatch("{empresaUsuarioId:long}/desactivar")]
    public async Task<IActionResult> Desactivar(
        long empresaId,
        long empresaUsuarioId,
        CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser()!;
        if (!currentUser.PuedeGestionarEmpresa(empresaId))
            return AuthHelper.ForbiddenResult("No tienes permiso para gestionar los usuarios de esta empresa.");

        var relacion = await _context.EmpresasUsuarios
            .FirstOrDefaultAsync(
                eu => eu.EmpresaUsuarioId == empresaUsuarioId && eu.EmpresaId == empresaId,
                cancellationToken);

        if (relacion is null) return NotFound();

        relacion.Activo = false;
        await _context.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private static EmpresaUsuarioResponseDto ToDto(EmpresaUsuario eu) => new()
    {
        EmpresaUsuarioId = eu.EmpresaUsuarioId,
        EmpresaId = eu.EmpresaId,
        UsuarioId = eu.UsuarioId,
        RolId = eu.RolId,
        Activo = eu.Activo,
        CreadoEn = eu.CreadoEn
    };
}
