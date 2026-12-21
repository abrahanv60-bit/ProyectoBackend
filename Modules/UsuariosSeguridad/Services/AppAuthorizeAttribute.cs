using Backend.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Modules.UsuariosSeguridad.Services;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AppAllowAnonymousAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class AppAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    public bool SoloAdminPlataforma { get; set; }
    public bool RequiereVendedorOAdmin { get; set; }
    public string? RolesPlataforma { get; set; }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor.EndpointMetadata.OfType<AppAllowAnonymousAttribute>().Any())
            return;

        var authUser = context.HttpContext.GetAuthUser();

        if (authUser is null)
        {
            var authHeader = context.HttpContext.Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(authHeader)
                || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    mensaje = "Autenticación requerida. Envía el encabezado 'Authorization: Bearer <token>'."
                });
                return;
            }

            var token = authHeader["Bearer ".Length..].Trim();
            var jwtService = context.HttpContext.RequestServices.GetRequiredService<JwtTokenService>();
            var (valido, error, usuarioId) = jwtService.ValidarToken(token);

            if (!valido)
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    mensaje = error ?? "Token inválido o expirado."
                });
                return;
            }

            var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var cancellationToken = context.HttpContext.RequestAborted;

            var (loadedUser, estadoError) = await AuthHelper.CargarUsuarioAutenticadoAsync(
                dbContext,
                usuarioId,
                cancellationToken);

            if (loadedUser is null)
            {
                context.Result = new UnauthorizedObjectResult(new
                {
                    mensaje = estadoError ?? "Usuario no autorizado."
                });
                return;
            }

            authUser = loadedUser;
            context.HttpContext.Items[AuthHelper.HttpContextUserKey] = authUser;
            context.HttpContext.User = authUser.ToClaimsPrincipal();
        }

        if (SoloAdminPlataforma && !authUser.EsAdminPlataforma)
        {
            context.Result = AuthHelper.ForbiddenResult(
                "Acceso denegado. Se requiere un rol de administrador de plataforma.");
            return;
        }

        if (RequiereVendedorOAdmin && !authUser.EsAdminPlataforma && !authUser.EsVendedor)
        {
            context.Result = AuthHelper.ForbiddenResult(
                "Acceso denegado. Se requiere pertenecer a una empresa vendedora o ser administrador de plataforma.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(RolesPlataforma))
        {
            var rolesRequeridos = RolesPlataforma
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (rolesRequeridos.Length > 0 && !authUser.TieneAlgunRolPlataforma(rolesRequeridos))
            {
                context.Result = AuthHelper.ForbiddenResult(
                    $"Acceso denegado. Se requiere uno de los siguientes roles de plataforma: {string.Join(", ", rolesRequeridos)}.");
                return;
            }
        }
    }
}

public static class AuthHelper
{
    public const string HttpContextUserKey = "__AppAuthUser";

    public static async Task<(AuthUser? User, string? Error)> CargarUsuarioAutenticadoAsync(
        AppDbContext context,
        long usuarioId,
        CancellationToken cancellationToken)
    {
        var usuario = await context.Usuarios
            .AsNoTracking()
            .Where(u => u.UsuarioId == usuarioId)
            .Select(u => new
            {
                u.UsuarioId,
                u.Email,
                u.Nombres,
                u.Apellidos,
                u.Estado
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (usuario is null)
            return (null, "El usuario del token no existe.");

        if (!string.Equals(usuario.Estado, "ACTIVO", StringComparison.OrdinalIgnoreCase))
            return (null, $"La cuenta se encuentra en estado '{usuario.Estado}'.");

        // Separación estricta de ámbitos: solo roles de ámbito PLATAFORMA en RolesPlataforma
        var rolesPlataforma = await context.UsuariosRoles
            .AsNoTracking()
            .Where(ur => ur.UsuarioId == usuarioId && ur.Rol.Ambito == "PLATAFORMA")
            .Select(ur => ur.Rol.Nombre)
            .ToListAsync(cancellationToken);

        // Solo relaciones activas; si en BD hubiera un rol mal vinculado, filtramos Ambito == EMPRESA para roles de empresa
        var empresasRelacion = await context.EmpresasUsuarios
            .AsNoTracking()
            .Where(eu => eu.UsuarioId == usuarioId && eu.Activo)
            .Select(eu => new
            {
                eu.EmpresaId,
                RolNombre = eu.Rol.Nombre,
                RolAmbito = eu.Rol.Ambito
            })
            .ToListAsync(cancellationToken);

        var empresasIds = empresasRelacion
            .Select(e => e.EmpresaId)
            .Distinct()
            .ToHashSet();

        var tiendasIds = empresasIds.Count == 0
            ? new HashSet<long>()
            : (await context.Tiendas
                .AsNoTracking()
                .Where(t => empresasIds.Contains(t.EmpresaId))
                .Select(t => t.TiendaId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        var rolesPlataformaNormalizados = rolesPlataforma
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rolesEmpresaNormalizados = empresasRelacion
            .Where(e => string.Equals(e.RolAmbito, "EMPRESA", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(e.RolNombre))
            .Select(e => e.RolNombre.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var authUser = new AuthUser
        {
            UsuarioId = usuario.UsuarioId,
            Email = usuario.Email,
            NombreCompleto = $"{usuario.Nombres} {usuario.Apellidos}".Trim(),
            RolesPlataforma = rolesPlataformaNormalizados,
            RolesEmpresa = rolesEmpresaNormalizados,
            EmpresasIds = empresasIds,
            TiendasIds = tiendasIds
        };

        return (authUser, null);
    }

    public static AuthUser? GetAuthUser(this HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(HttpContextUserKey, out var value)
            ? value as AuthUser
            : null;
    }

    public static async Task<AuthUser?> TryCargarUsuarioDesdeHeaderAsync(
        HttpContext httpContext,
        JwtTokenService jwtService,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var cached = httpContext.GetAuthUser();
        if (cached is not null)
            return cached;

        var authHeader = httpContext.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader)
            || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var token = authHeader["Bearer ".Length..].Trim();
        var (valido, _, usuarioId) = jwtService.ValidarToken(token);
        if (!valido)
            return null;

        var (loadedUser, _) = await CargarUsuarioAutenticadoAsync(dbContext, usuarioId, cancellationToken);
        if (loadedUser is not null)
        {
            httpContext.Items[HttpContextUserKey] = loadedUser;
            httpContext.User = loadedUser.ToClaimsPrincipal();
        }

        return loadedUser;
    }

    public static ObjectResult ForbiddenResult(string mensaje) =>
        new(new { mensaje }) { StatusCode = StatusCodes.Status403Forbidden };
}
