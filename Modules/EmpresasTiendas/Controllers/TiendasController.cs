using Backend.Data;
using Backend.Modules.EmpresasTiendas.DTOs.Tiendas;
using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.EmpresasTiendas.Controllers;

[ApiController]
[Route("api/tiendas")]
[AppAuthorize]
public class TiendasController : ControllerBase
{
    private static readonly HashSet<string> EstadosPermitidos = ["ACTIVA", "PAUSADA", "CERRADA"];
    private readonly AppDbContext _context;
    private readonly JwtTokenService _jwtTokenService;

    public TiendasController(AppDbContext context, JwtTokenService jwtTokenService)
    {
        _context = context;
        _jwtTokenService = jwtTokenService;
    }

    [HttpGet]
    [AppAllowAnonymous]
    public async Task<ActionResult<IEnumerable<TiendaResponseDto>>> GetAll(
        [FromQuery] long? empresaId,
        [FromQuery] string? estado,
        [FromQuery] bool incluirInactivas = false,
        CancellationToken cancellationToken = default)
    {
        var authUser = await AuthHelper.TryCargarUsuarioDesdeHeaderAsync(
            HttpContext,
            _jwtTokenService,
            _context,
            cancellationToken);

        var query = _context.Tiendas.AsNoTracking().AsQueryable();

        if (empresaId.HasValue)
            query = query.Where(t => t.EmpresaId == empresaId.Value);

        var esAdmin = authUser?.EsAdminPlataforma == true;
        var esDuenoEmpresaConsultada = empresaId.HasValue
            && authUser is not null
            && authUser.PuedeGestionarEmpresa(empresaId.Value);

        if (!string.IsNullOrWhiteSpace(estado))
        {
            var estadoNormalizado = estado.Trim().ToUpperInvariant();
            if (!EstadosPermitidos.Contains(estadoNormalizado))
            {
                return BadRequest(new
                {
                    mensaje = "Estado inválido. Valores permitidos: ACTIVA, PAUSADA, CERRADA."
                });
            }

            if (estadoNormalizado != "ACTIVA" && !esAdmin && !esDuenoEmpresaConsultada)
            {
                if (authUser is { EsVendedor: true })
                {
                    query = query.Where(t => authUser.EmpresasIds.Contains(t.EmpresaId)
                        && t.Estado == estadoNormalizado);
                }
                else
                {
                    return AuthHelper.ForbiddenResult("No tienes permiso para consultar tiendas pausadas o cerradas.");
                }
            }
            else
            {
                query = query.Where(t => t.Estado == estadoNormalizado);
            }
        }
        else if (esAdmin)
        {
            if (!incluirInactivas && !empresaId.HasValue)
                query = query.Where(t => t.Estado == "ACTIVA");
        }
        else if (esDuenoEmpresaConsultada)
        {
            // El dueño que consulta explícitamente su empresaId ve todas sus tiendas (ACTIVA, PAUSADA, CERRADA)
        }
        else if (incluirInactivas && authUser is { EsVendedor: true })
        {
            query = query.Where(t => t.Estado == "ACTIVA" || authUser.EmpresasIds.Contains(t.EmpresaId));
        }
        else
        {
            query = query.Where(t => t.Estado == "ACTIVA");
        }

        var tiendas = await query
            .OrderBy(t => t.NombreTienda)
            .ToListAsync(cancellationToken);

        return Ok(tiendas.Select(ToDto));
    }

    [HttpGet("slug/{slug}")]
    [AppAllowAnonymous]
    public async Task<ActionResult<TiendaResponseDto>> GetBySlug(
        string slug,
        CancellationToken cancellationToken)
    {
        var slugNormalizado = slug.Trim().ToLowerInvariant();
        var tienda = await _context.Tiendas
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Slug == slugNormalizado, cancellationToken);

        if (tienda is null)
            return NotFound(new { mensaje = $"Tienda con slug '{slugNormalizado}' no encontrada." });

        if (tienda.Estado != "ACTIVA")
        {
            var authUser = await AuthHelper.TryCargarUsuarioDesdeHeaderAsync(
                HttpContext,
                _jwtTokenService,
                _context,
                cancellationToken);

            if (authUser is null || !authUser.PuedeGestionarEmpresa(tienda.EmpresaId))
                return NotFound(new { mensaje = $"Tienda con slug '{slugNormalizado}' no encontrada." });
        }

        return Ok(ToDto(tienda));
    }

    [HttpGet("{id:long}")]
    [AppAllowAnonymous]
    public async Task<ActionResult<TiendaResponseDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var tienda = await _context.Tiendas
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TiendaId == id, cancellationToken);

        if (tienda is null)
            return NotFound(new { mensaje = $"Tienda con ID {id} no encontrada." });

        if (tienda.Estado != "ACTIVA")
        {
            var authUser = await AuthHelper.TryCargarUsuarioDesdeHeaderAsync(
                HttpContext,
                _jwtTokenService,
                _context,
                cancellationToken);

            if (authUser is null || !authUser.PuedeGestionarEmpresa(tienda.EmpresaId))
                return NotFound(new { mensaje = $"Tienda con ID {id} no encontrada." });
        }

        return Ok(ToDto(tienda));
    }

    [HttpPost]
    public async Task<ActionResult<TiendaResponseDto>> Create(CrearTiendaDto dto, CancellationToken cancellationToken)
    {
        if (!PuedeGestionar(dto.EmpresaId))
            return AuthHelper.ForbiddenResult("No perteneces a esa empresa.");

        if (!await _context.Empresas.AnyAsync(e => e.EmpresaId == dto.EmpresaId, cancellationToken))
            return NotFound(new { mensaje = "Empresa no encontrada." });

        var error = await Validar(dto, dto.EmpresaId, null, cancellationToken);
        if (error is not null) return BadRequest(new { mensaje = error });

        var tienda = new Tienda { EmpresaId = dto.EmpresaId, CreadoEn = DateTime.UtcNow };
        Copiar(dto, tienda);
        _context.Tiendas.Add(tienda);
        await _context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = tienda.TiendaId }, ToDto(tienda));
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, ActualizarTiendaDto dto, CancellationToken cancellationToken)
    {
        var tienda = await _context.Tiendas.FirstOrDefaultAsync(t => t.TiendaId == id, cancellationToken);
        if (tienda is null) return NotFound();
        if (!PuedeGestionar(tienda.EmpresaId))
            return AuthHelper.ForbiddenResult("La tienda es de otra empresa.");

        var error = await Validar(dto, tienda.EmpresaId, id, cancellationToken);
        if (error is not null) return BadRequest(new { mensaje = error });

        Copiar(dto, tienda);
        tienda.Estado = dto.Estado;
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    // No se borra: los pedidos históricos la referencian. Se marca como cerrada.
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Cerrar(long id, CancellationToken cancellationToken)
    {
        var tienda = await _context.Tiendas.FirstOrDefaultAsync(t => t.TiendaId == id, cancellationToken);
        if (tienda is null) return NotFound();
        if (!PuedeGestionar(tienda.EmpresaId))
            return AuthHelper.ForbiddenResult("La tienda es de otra empresa.");

        tienda.Estado = "CERRADA";
        await _context.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool PuedeGestionar(long empresaId)
    {
        var user = HttpContext.GetAuthUser()!;
        return user.PuedeGestionarEmpresa(empresaId);
    }

    private async Task<string?> Validar(
        TiendaDatosDto dto, long empresaId, long? tiendaId, CancellationToken cancellationToken)
    {
        if (await _context.Tiendas.AnyAsync(t => t.Slug == dto.Slug && t.TiendaId != tiendaId, cancellationToken))
            return "El slug ya está en uso.";

        if (dto.SucursalPrincipalId is long sucursalId && !await _context.Sucursales.AnyAsync(
                s => s.SucursalId == sucursalId && s.EmpresaId == empresaId, cancellationToken))
            return "La sucursal principal no pertenece a la empresa.";

        return null;
    }

    private static void Copiar(TiendaDatosDto dto, Tienda tienda)
    {
        tienda.SucursalPrincipalId = dto.SucursalPrincipalId;
        tienda.NombreTienda = dto.NombreTienda.Trim();
        tienda.Slug = dto.Slug;
        tienda.Descripcion = dto.Descripcion;
        tienda.LogoUrl = dto.LogoUrl;
        tienda.BannerUrl = dto.BannerUrl;
        tienda.MonedaDefecto = dto.MonedaDefecto.ToUpperInvariant();
        tienda.ZonaHoraria = dto.ZonaHoraria;
        tienda.PoliticaDevoluciones = dto.PoliticaDevoluciones;
        tienda.TiempoPreparacionHoras = dto.TiempoPreparacionHoras;
    }

    private static TiendaResponseDto ToDto(Tienda t) => new(
        t.TiendaId, t.EmpresaId, t.SucursalPrincipalId, t.NombreTienda, t.Slug, t.Descripcion,
        t.LogoUrl, t.BannerUrl, t.MonedaDefecto, t.ZonaHoraria, t.PoliticaDevoluciones,
        t.TiempoPreparacionHoras, t.CalificacionPromedio, t.Estado, t.CreadoEn);
}
