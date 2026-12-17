using Backend.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Modules.PedidosPromociones.Services;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class PedidosAllowAnonymousAttribute : Attribute
{
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class PedidosAuthorizeAttribute : Attribute, IAsyncAuthorizationFilter
{
    public string? Roles { get; set; }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.ActionDescriptor.EndpointMetadata.OfType<PedidosAllowAnonymousAttribute>().Any())
            return;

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
        var configuration = context.HttpContext.RequestServices.GetService<IConfiguration>();
        var (valido, error, usuarioId) = PedidosJwtService.ValidarToken(configuration, token);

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

        var (authUser, estadoError) = await PedidosAuthHelper.CargarUsuarioAutenticadoAsync(
            dbContext,
            usuarioId,
            cancellationToken);

        if (authUser is null)
        {
            context.Result = new UnauthorizedObjectResult(new
            {
                mensaje = estadoError ?? "Usuario no autorizado."
            });
            return;
        }

        if (!string.IsNullOrWhiteSpace(Roles))
        {
            var rolesRequeridos = Roles
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (rolesRequeridos.Length > 0 && !authUser.TieneAlgunRol(rolesRequeridos))
            {
                context.Result = new ObjectResult(new
                {
                    mensaje = $"Acceso denegado. Se requiere uno de los siguientes roles: {string.Join(", ", rolesRequeridos)}."
                })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
                return;
            }
        }

        context.HttpContext.Items[PedidosAuthHelper.HttpContextUserKey] = authUser;
        context.HttpContext.User = authUser.ToClaimsPrincipal();
    }
}

internal static class PedidosAuthHelper
{
    public const string HttpContextUserKey = "__PedidosPromocionesAuthUser";

    public static async Task<(PedidosAuthUser? User, string? Error)> CargarUsuarioAutenticadoAsync(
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

        var rolesPlataforma = await context.UsuariosRoles
            .AsNoTracking()
            .Where(ur => ur.UsuarioId == usuarioId)
            .Select(ur => ur.Rol.Nombre)
            .ToListAsync(cancellationToken);

        var empresasRelacion = await context.EmpresasUsuarios
            .AsNoTracking()
            .Where(eu => eu.UsuarioId == usuarioId && eu.Activo)
            .Select(eu => new { eu.EmpresaId, RolNombre = eu.Rol.Nombre })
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

        var todosLosRoles = rolesPlataforma
            .Concat(empresasRelacion.Select(e => e.RolNombre))
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var authUser = new PedidosAuthUser
        {
            UsuarioId = usuario.UsuarioId,
            Email = usuario.Email,
            NombreCompleto = $"{usuario.Nombres} {usuario.Apellidos}".Trim(),
            Roles = todosLosRoles,
            EmpresasIds = empresasIds,
            TiendasIds = tiendasIds
        };

        return (authUser, null);
    }

    public static PedidosAuthUser? GetPedidosAuthUser(this HttpContext httpContext)
    {
        return httpContext.Items.TryGetValue(HttpContextUserKey, out var value)
            ? value as PedidosAuthUser
            : null;
    }

    public static ObjectResult ForbiddenResult(string mensaje) =>
        new(new { mensaje }) { StatusCode = StatusCodes.Status403Forbidden };
}
