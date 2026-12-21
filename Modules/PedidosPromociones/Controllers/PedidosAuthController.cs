using Backend.Data;
using Backend.Modules.InventarioCompra.Services;
using Backend.Modules.PedidosPromociones.DTOs;
using Backend.Modules.UsuariosSeguridad.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.PedidosPromociones.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PedidosAuthController : ControllerBase
{
    private const string GuestSessionHeader = "X-Token-Sesion";
    private readonly AppDbContext _context;
    private readonly JwtTokenService _jwtTokenService;
    private readonly CarritoMergeService _carritoMergeService;

    public PedidosAuthController(
        AppDbContext context,
        JwtTokenService jwtTokenService,
        CarritoMergeService carritoMergeService)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
        _carritoMergeService = carritoMergeService;
    }

    [HttpPost("register")]
    [AppAllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(
        [FromBody] RegistroPedidosDto input,
        CancellationToken cancellationToken)
    {
        var emailNormalizado = input.Email.Trim().ToLowerInvariant();
        var emailExiste = await _context.Usuarios
            .AnyAsync(u => u.Email.ToLower() == emailNormalizado, cancellationToken);

        if (emailExiste)
            return Conflict(new { mensaje = $"Ya existe un usuario registrado con el email '{emailNormalizado}'." });

        var ahora = DateTime.UtcNow;
        var usuario = new Usuario
        {
            Email = emailNormalizado,
            PasswordHash = PasswordHasher.HashPassword(input.Password),
            Nombres = input.Nombres.Trim(),
            Apellidos = input.Apellidos.Trim(),
            Telefono = string.IsNullOrWhiteSpace(input.Telefono) ? null : input.Telefono.Trim(),
            Estado = "ACTIVO",
            EmailVerificado = false,
            UltimoAcceso = ahora,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };

        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync(cancellationToken);

        var tokenInvitado = Request.Headers[GuestSessionHeader].ToString();
        if (!string.IsNullOrWhiteSpace(tokenInvitado))
        {
            await _carritoMergeService.FusionarCarritoInvitadoAsync(
                usuario.UsuarioId,
                tokenInvitado,
                cancellationToken);
        }

        var (authUser, _) = await AuthHelper.CargarUsuarioAutenticadoAsync(
            _context,
            usuario.UsuarioId,
            cancellationToken);

        return CreatedAtAction(nameof(Me), CrearAuthResponse(usuario, authUser));
    }

    [HttpPost("login")]
    [AppAllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(
        [FromBody] LoginPedidosDto input,
        CancellationToken cancellationToken)
    {
        var emailNormalizado = input.Email.Trim().ToLowerInvariant();
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Email.ToLower() == emailNormalizado, cancellationToken);

        if (usuario is null || !PasswordHasher.VerifyPassword(input.Password, usuario.PasswordHash))
            return Unauthorized(new { mensaje = "Credenciales inválidas." });

        if (!string.Equals(usuario.Estado, "ACTIVO", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                mensaje = $"El usuario se encuentra en estado '{usuario.Estado}' y no puede iniciar sesión."
            });
        }

        usuario.UltimoAcceso = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        var tokenInvitado = Request.Headers[GuestSessionHeader].ToString();
        if (!string.IsNullOrWhiteSpace(tokenInvitado))
        {
            await _carritoMergeService.FusionarCarritoInvitadoAsync(
                usuario.UsuarioId,
                tokenInvitado,
                cancellationToken);
        }

        var (authUser, _) = await AuthHelper.CargarUsuarioAutenticadoAsync(
            _context,
            usuario.UsuarioId,
            cancellationToken);

        return Ok(CrearAuthResponse(usuario, authUser));
    }

    private AuthResponseDto CrearAuthResponse(Usuario usuario, AuthUser? authUser)
    {
        var rolesPlataforma = authUser?.RolesPlataforma ?? [];
        var rolesEmpresa = authUser?.RolesEmpresa ?? [];
        var empresasIds = authUser?.EmpresasIds ?? new HashSet<long>();
        var tiendasIds = authUser?.TiendasIds ?? new HashSet<long>();

        var (token, expiraEn) = _jwtTokenService.GenerarToken(
            usuario.UsuarioId,
            usuario.Email,
            $"{usuario.Nombres} {usuario.Apellidos}".Trim(),
            rolesPlataforma,
            rolesEmpresa,
            empresasIds,
            tiendasIds);

        return new AuthResponseDto
        {
            Token = token,
            Tipo = "Bearer",
            ExpiraEn = expiraEn,
            Usuario = new AuthUsuarioInfoDto
            {
                UsuarioId = usuario.UsuarioId,
                Email = usuario.Email,
                Nombres = usuario.Nombres,
                Apellidos = usuario.Apellidos,
                Roles = rolesPlataforma.Concat(rolesEmpresa).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                EmpresasIds = empresasIds.ToList(),
                TiendasIds = tiendasIds.ToList()
            }
        };
    }

    [HttpGet("me")]
    [AppAuthorize]
    public async Task<ActionResult<AuthUsuarioInfoDto>> Me(CancellationToken cancellationToken)
    {
        var currentUser = HttpContext.GetAuthUser();
        if (currentUser is null)
            return Unauthorized(new { mensaje = "No autenticado." });

        var usuario = await _context.Usuarios
            .AsNoTracking()
            .Where(u => u.UsuarioId == currentUser.UsuarioId)
            .Select(u => new { u.UsuarioId, u.Email, u.Nombres, u.Apellidos })
            .FirstOrDefaultAsync(cancellationToken);

        if (usuario is null)
            return Unauthorized(new { mensaje = "Usuario no encontrado." });

        return Ok(new AuthUsuarioInfoDto
        {
            UsuarioId = usuario.UsuarioId,
            Email = usuario.Email,
            Nombres = usuario.Nombres,
            Apellidos = usuario.Apellidos,
            Roles = currentUser.RolesPlataforma
                .Concat(currentUser.RolesEmpresa)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            EmpresasIds = currentUser.EmpresasIds.ToList(),
            TiendasIds = currentUser.TiendasIds.ToList()
        });
    }
}
