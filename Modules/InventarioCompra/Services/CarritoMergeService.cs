using Backend.Data;
using Backend.Modules.InventarioCompra.Entities;
using Microsoft.EntityFrameworkCore;

namespace Backend.Modules.InventarioCompra.Services;

public sealed class CarritoMergeService
{
    private readonly AppDbContext _context;

    public CarritoMergeService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Fusiona los ítems válidos del carrito activo de invitado (identificado por tokenSesion)
    /// dentro del carrito activo del usuario autenticado, marcando el carrito invitado como ABANDONADO.
    /// </summary>
    public async Task<Carrito?> FusionarCarritoInvitadoAsync(
        long usuarioId,
        string? tokenSesion,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(tokenSesion))
            return null;

        var tokenLimpio = tokenSesion.Trim();

        var carritoInvitado = await _context.Carritos
            .Include(c => c.Detalles)
            .FirstOrDefaultAsync(
                c => c.Estado == CarritoEstados.ACTIVO
                    && c.UsuarioId == null
                    && c.TokenSesion == tokenLimpio,
                cancellationToken);

        if (carritoInvitado is null || carritoInvitado.Detalles.Count == 0)
        {
            if (carritoInvitado is not null)
            {
                carritoInvitado.Estado = CarritoEstados.ABANDONADO;
                carritoInvitado.ActualizadoEn = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
            }

            return await _context.Carritos
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    c => c.Estado == CarritoEstados.ACTIVO && c.UsuarioId == usuarioId,
                    cancellationToken);
        }

        var varianteIdsInvitado = carritoInvitado.Detalles
            .Select(d => d.VarianteId)
            .Distinct()
            .ToList();

        var variantesVendibles = (await _context.ProductosVariantes
            .AsNoTracking()
            .Where(v => varianteIdsInvitado.Contains(v.VarianteId)
                && v.Activa
                && v.Producto.Estado == "PUBLICADO"
                && v.Producto.Tienda.Estado == "ACTIVA")
            .Select(v => v.VarianteId)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var carritoUsuario = await _context.Carritos
            .Include(c => c.Detalles)
            .FirstOrDefaultAsync(
                c => c.Estado == CarritoEstados.ACTIVO && c.UsuarioId == usuarioId,
                cancellationToken);

        var ahora = DateTime.UtcNow;

        if (variantesVendibles.Count > 0)
        {
            if (carritoUsuario is null)
            {
                carritoUsuario = new Carrito
                {
                    UsuarioId = usuarioId,
                    TokenSesion = null,
                    Estado = CarritoEstados.ACTIVO,
                    CreadoEn = ahora,
                    ActualizadoEn = ahora
                };
                _context.Carritos.Add(carritoUsuario);
            }

            foreach (var itemInvitado in carritoInvitado.Detalles)
            {
                if (!variantesVendibles.Contains(itemInvitado.VarianteId))
                    continue;

                var existente = carritoUsuario.Detalles
                    .FirstOrDefault(d => d.VarianteId == itemInvitado.VarianteId);

                if (existente is null)
                {
                    carritoUsuario.Detalles.Add(new CarritoDetalle
                    {
                        VarianteId = itemInvitado.VarianteId,
                        Cantidad = itemInvitado.Cantidad,
                        AgregadoEn = ahora
                    });
                }
                else
                {
                    existente.Cantidad += itemInvitado.Cantidad;
                }
            }

            carritoUsuario.ActualizadoEn = ahora;
        }

        carritoInvitado.Estado = CarritoEstados.ABANDONADO;
        carritoInvitado.ActualizadoEn = ahora;

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return carritoUsuario;
    }
}
