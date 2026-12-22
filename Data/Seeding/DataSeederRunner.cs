using System.Text.Json;
using Backend.Modules.Catalogo.Entities;
using Backend.Modules.EmpresasTiendas.Entities;
using Backend.Modules.InventarioCompra.Entities;
using Backend.Modules.PagosEnvios.Entities;
using Backend.Modules.PedidosPromociones.Entities;
using Backend.Modules.PedidosPromociones.Services;
using Backend.Modules.UsuariosSeguridad.Entities;
using Backend.Modules.UsuariosSeguridad.Services;
using Microsoft.EntityFrameworkCore;
using static Backend.Data.Seeding.SeedData;

namespace Backend.Data.Seeding;

/// <summary>
/// Ejecuta el seeding dentro de una única transacción. Cada sección busca primero por clave natural
/// y solo inserta lo que falta (idempotencia total).
/// </summary>
internal sealed class DataSeederRunner
{
    private const string RefTipoSeed = "SEED";

    private readonly AppDbContext _db;
    private readonly ILogger _logger;
    private readonly DateTime _ahora = DateTime.UtcNow;
    private int _insertados;

    private readonly Dictionary<string, Rol> _roles = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Permiso> _permisos = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Usuario> _usuarios = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Direccion> _direccionesCompradores = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Empresa> _empresas = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Usuario> _duenos = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Almacen> _almacenes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Tienda> _tiendas = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Marcas> _marcas = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Categorias> _categorias = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Atributo> _atributos = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, VarianteInfo> _variantes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, EstadoPedido> _estados = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Promocion> _promociones = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, MetodoPago> _metodosPago = new(StringComparer.OrdinalIgnoreCase);

    private sealed record VarianteInfo(
        ProductoVariante Variante,
        string NombreProducto,
        string EmpresaCodigo,
        int StockInicial);

    public DataSeederRunner(AppDbContext db, ILogger logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        _logger.LogInformation("Iniciando seeding de datos ficticios (idempotente)...");

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);

        await SeedSeguridadAsync(ct);
        await SeedEmpresasTiendasAsync(ct);
        await SeedCatalogoAsync(ct);
        await SeedInventarioAsync(ct);
        await SeedEstadosYPromocionesAsync(ct);
        await SeedMetodosPagoAsync(ct);
        await SeedCarritoYListaDeseosAsync(ct);
        await SeedPedidosHistoricosAsync(ct);

        await transaction.CommitAsync(ct);

        await LogResumenAsync(ct);
    }

    // ═════════════════════════ UsuariosSeguridad ═════════════════════════

    private async Task SeedSeguridadAsync(CancellationToken ct)
    {
        foreach (var (nombre, ambito, descripcion) in Roles)
        {
            var rol = await _db.Roles.FirstOrDefaultAsync(r => r.Nombre == nombre, ct);
            if (rol is null)
            {
                rol = new Rol { Nombre = nombre, Ambito = ambito, Descripcion = descripcion };
                _db.Roles.Add(rol);
            }
            else if (!string.Equals(rol.Ambito, ambito, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "El rol '{Rol}' ya existe con ámbito '{Actual}' (esperado '{Esperado}'). No se modifica.",
                    nombre, rol.Ambito, ambito);
            }

            _roles[nombre] = rol;
        }

        foreach (var (codigo, modulo, descripcion) in Permisos)
        {
            var permiso = await _db.Permisos.FirstOrDefaultAsync(p => p.Codigo == codigo, ct);
            if (permiso is null)
            {
                permiso = new Permiso { Codigo = codigo, Modulo = modulo, Descripcion = descripcion };
                _db.Permisos.Add(permiso);
            }

            _permisos[codigo] = permiso;
        }

        await GuardarAsync(ct);

        foreach (var (rolNombre, codigos) in PermisosPorRol)
        {
            var rol = _roles[rolNombre];
            var asignados = await _db.RolesPermisos
                .Where(rp => rp.RolId == rol.RolId)
                .Select(rp => rp.PermisoId)
                .ToListAsync(ct);

            foreach (var codigo in codigos)
            {
                var permisoId = _permisos[codigo].PermisoId;
                if (!asignados.Contains(permisoId))
                    _db.RolesPermisos.Add(new RolPermiso { RolId = rol.RolId, PermisoId = permisoId });
            }
        }

        foreach (var def in Usuarios)
        {
            var email = def.Email.ToLowerInvariant();
            var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);
            if (usuario is null)
            {
                usuario = new Usuario
                {
                    Email = email,
                    PasswordHash = PasswordHasher.HashPassword(def.Password),
                    Nombres = def.Nombres,
                    Apellidos = def.Apellidos,
                    Telefono = def.Telefono,
                    Estado = "ACTIVO",
                    EmailVerificado = true,
                    CreadoEn = _ahora.AddDays(-120),
                    ActualizadoEn = _ahora.AddDays(-120)
                };
                _db.Usuarios.Add(usuario);
            }

            _usuarios[email] = usuario;
        }

        await GuardarAsync(ct);

        foreach (var def in Usuarios.Where(u => u.RolPlataforma is not null))
        {
            var usuario = _usuarios[def.Email];
            var rol = _roles[def.RolPlataforma!];
            var asignado = await _db.UsuariosRoles
                .AnyAsync(ur => ur.UsuarioId == usuario.UsuarioId && ur.RolId == rol.RolId, ct);

            if (!asignado)
            {
                _db.UsuariosRoles.Add(new UsuarioRol
                {
                    UsuarioId = usuario.UsuarioId,
                    RolId = rol.RolId,
                    AsignadoEn = _ahora.AddDays(-120)
                });
            }
        }

        foreach (var (email, dirDef) in DireccionesCompradores)
        {
            var usuario = _usuarios[email];
            _direccionesCompradores[email] = await AsegurarDireccionAsync(usuario.UsuarioId, dirDef, ct);
        }

        await GuardarAsync(ct);
    }

    private async Task<Direccion> AsegurarDireccionAsync(long usuarioId, DireccionSeed def, CancellationToken ct)
    {
        var direccion = await _db.Direcciones
            .FirstOrDefaultAsync(d => d.UsuarioId == usuarioId && d.Alias == def.Alias, ct);

        if (direccion is not null)
            return direccion;

        var yaTienePrincipal = await _db.Direcciones
            .AnyAsync(d => d.UsuarioId == usuarioId && d.EsPrincipal, ct);

        direccion = new Direccion
        {
            UsuarioId = usuarioId,
            Alias = def.Alias,
            PaisIso = "BO",
            DepartamentoEstado = def.DepartamentoEstado,
            Ciudad = def.Ciudad,
            CodigoPostal = def.CodigoPostal,
            LineaDireccion1 = def.LineaDireccion1,
            LineaDireccion2 = def.LineaDireccion2,
            Referencia = def.Referencia,
            Latitud = def.Latitud,
            Longitud = def.Longitud,
            EsPrincipal = !yaTienePrincipal
        };

        _db.Direcciones.Add(direccion);
        return direccion;
    }

    // ═════════════════════════ EmpresasTiendas ═════════════════════════

    private async Task SeedEmpresasTiendasAsync(CancellationToken ct)
    {
        var admin = _usuarios[EmailAdmin];

        foreach (var def in Empresas)
        {
            var dueno = _usuarios[def.EmailDueno];
            _duenos[def.Codigo] = dueno;

            var empresa = await _db.Empresas
                .FirstOrDefaultAsync(e => e.IdentificacionFiscal == def.IdentificacionFiscal, ct);

            if (empresa is null)
            {
                empresa = new Empresa
                {
                    RazonSocial = def.RazonSocial,
                    NombreComercial = def.NombreComercial,
                    IdentificacionFiscal = def.IdentificacionFiscal,
                    EmailCorporativo = def.EmailCorporativo,
                    TelefonoCorporativo = def.TelefonoCorporativo,
                    EstadoVerificacion = "VERIFICADA",
                    TasaComisionBase = def.TasaComisionBase,
                    CreadoEn = _ahora.AddDays(-100)
                };
                _db.Empresas.Add(empresa);
            }

            var direccion = await AsegurarDireccionAsync(dueno.UsuarioId, def.Direccion, ct);
            await GuardarAsync(ct);
            _empresas[def.Codigo] = empresa;

            await AsegurarEmpresaUsuarioAsync(empresa.EmpresaId, dueno.UsuarioId, _roles["DUENO_EMPRESA"].RolId, ct);

            if (def.EmailGestor is not null)
            {
                await AsegurarEmpresaUsuarioAsync(
                    empresa.EmpresaId,
                    _usuarios[def.EmailGestor].UsuarioId,
                    _roles["GESTOR_TIENDA"].RolId,
                    ct);
            }

            var documentoExiste = await _db.DocumentosEmpresas
                .AnyAsync(d => d.EmpresaId == empresa.EmpresaId && d.TipoDocumento == "REGISTRO_FISCAL", ct);

            if (!documentoExiste)
            {
                _db.DocumentosEmpresas.Add(new DocumentoEmpresa
                {
                    EmpresaId = empresa.EmpresaId,
                    TipoDocumento = "REGISTRO_FISCAL",
                    UrlArchivo = $"https://storage.marketplace.test/documentos/{def.IdentificacionFiscal}/registro-fiscal.pdf",
                    EstadoRevision = "APROBADO",
                    Observaciones = "Registro fiscal verificado por el equipo de la plataforma.",
                    RevisadoPor = admin.UsuarioId,
                    SubidoEn = _ahora.AddDays(-98)
                });
            }

            var sucursal = await _db.Sucursales
                .FirstOrDefaultAsync(s => s.EmpresaId == empresa.EmpresaId && s.CodigoSucursal == def.CodigoSucursal, ct);

            if (sucursal is null)
            {
                sucursal = new Sucursal
                {
                    EmpresaId = empresa.EmpresaId,
                    DireccionId = direccion.DireccionId,
                    Nombre = def.NombreSucursal,
                    CodigoSucursal = def.CodigoSucursal,
                    Telefono = def.TelefonoCorporativo,
                    Activa = true
                };
                _db.Sucursales.Add(sucursal);
                await GuardarAsync(ct);
            }

            var almacen = await _db.Almacenes
                .FirstOrDefaultAsync(a => a.EmpresaId == empresa.EmpresaId && a.CodigoAlmacen == def.CodigoAlmacen, ct);

            if (almacen is null)
            {
                almacen = new Almacen
                {
                    EmpresaId = empresa.EmpresaId,
                    SucursalId = sucursal.SucursalId,
                    DireccionId = direccion.DireccionId,
                    Nombre = def.NombreAlmacen,
                    CodigoAlmacen = def.CodigoAlmacen,
                    Activo = true
                };
                _db.Almacenes.Add(almacen);
            }

            var tienda = await _db.Tiendas.FirstOrDefaultAsync(t => t.Slug == def.TiendaSlug, ct);
            if (tienda is null)
            {
                tienda = new Tienda
                {
                    EmpresaId = empresa.EmpresaId,
                    SucursalPrincipalId = sucursal.SucursalId,
                    NombreTienda = def.TiendaNombre,
                    Slug = def.TiendaSlug,
                    Descripcion = def.TiendaDescripcion,
                    LogoUrl = def.TiendaLogoUrl,
                    BannerUrl = def.TiendaBannerUrl,
                    MonedaDefecto = Moneda,
                    ZonaHoraria = "America/La_Paz",
                    PoliticaDevoluciones = def.PoliticaDevoluciones,
                    TiempoPreparacionHoras = def.TiempoPreparacionHoras,
                    CalificacionPromedio = def.CalificacionPromedio,
                    Estado = "ACTIVA",
                    CreadoEn = _ahora.AddDays(-95)
                };
                _db.Tiendas.Add(tienda);
            }
            else if (tienda.EmpresaId != empresa.EmpresaId)
            {
                _logger.LogWarning(
                    "El slug de tienda '{Slug}' ya pertenece a otra empresa (ID {EmpresaId}). Se reutiliza tal cual.",
                    def.TiendaSlug, tienda.EmpresaId);
            }

            await GuardarAsync(ct);

            _almacenes[def.Codigo] = almacen;
            _tiendas[def.Codigo] = tienda;
        }
    }

    private async Task AsegurarEmpresaUsuarioAsync(long empresaId, long usuarioId, int rolId, CancellationToken ct)
    {
        var existe = await _db.EmpresasUsuarios
            .AnyAsync(eu => eu.EmpresaId == empresaId && eu.UsuarioId == usuarioId, ct);

        if (!existe)
        {
            _db.EmpresasUsuarios.Add(new EmpresaUsuario
            {
                EmpresaId = empresaId,
                UsuarioId = usuarioId,
                RolId = rolId,
                Activo = true,
                CreadoEn = _ahora.AddDays(-100)
            });
        }
    }

    // ═════════════════════════ Catálogo ═════════════════════════

    private async Task SeedCatalogoAsync(CancellationToken ct)
    {
        foreach (var (nombre, slug) in SeedData.Marcas)
        {
            var marca = await _db.Marcas.FirstOrDefaultAsync(m => m.Slug == slug || m.Nombre == nombre, ct);
            if (marca is null)
            {
                marca = new Marcas
                {
                    Nombre = nombre,
                    Slug = slug,
                    LogoUrl = $"https://picsum.photos/seed/marca-{slug}/200/200",
                    Activa = true
                };
                _db.Marcas.Add(marca);
            }

            _marcas[slug] = marca;
        }

        foreach (var (slug, nombre, padreSlug) in SeedData.Categorias)
        {
            var categoria = await _db.Categorias.FirstOrDefaultAsync(c => c.Slug == slug, ct);
            if (categoria is null)
            {
                var padre = padreSlug is null ? null : _categorias[padreSlug];
                categoria = new Categorias
                {
                    Nombre = nombre,
                    Slug = slug,
                    CategoriaPadre = padre,
                    Nivel = (short)(padre is null ? 1 : 2),
                    Activa = true
                };
                _db.Categorias.Add(categoria);
            }

            _categorias[slug] = categoria;
        }

        foreach (var (nombre, tipoDato, unidad) in Atributos)
        {
            var atributo = await _db.Atributos.FirstOrDefaultAsync(a => a.Nombre == nombre, ct);
            if (atributo is null)
            {
                atributo = new Atributo { Nombre = nombre, TipoDato = tipoDato, UnidadMedida = unidad };
                _db.Atributos.Add(atributo);
            }

            _atributos[nombre] = atributo;
        }

        await GuardarAsync(ct);

        var indiceCodigoBarras = 0;

        foreach (var def in SeedData.Productos)
        {
            var tienda = _tiendas[def.EmpresaCodigo];

            var producto = await _db.Productos
                .Include(p => p.Variantes)
                .FirstOrDefaultAsync(p => p.TiendaId == tienda.TiendaId && p.Slug == def.Slug, ct);

            var productoNuevo = producto is null;
            if (producto is null)
            {
                producto = new Productos
                {
                    TiendaId = tienda.TiendaId,
                    MarcaId = _marcas[def.MarcaSlug].MarcaId,
                    Nombre = def.Nombre,
                    Slug = def.Slug,
                    DescripcionCorta = def.DescripcionCorta,
                    DescripcionLarga = def.DescripcionLarga,
                    TipoProducto = "FISICO",
                    Estado = "PUBLICADO",
                    CreadoEn = _ahora.AddDays(-60)
                };
                _db.Productos.Add(producto);
            }

            for (var i = 0; i < def.CategoriaSlugs.Length; i++)
            {
                var categoria = _categorias[def.CategoriaSlugs[i]];
                var asignada = !productoNuevo && await _db.ProductosCategorias
                    .AnyAsync(pc => pc.ProductoId == producto.ProductoId && pc.CategoriaId == categoria.CategoriaId, ct);

                if (!asignada)
                {
                    producto.ProductosCategorias.Add(new ProductosCategorias
                    {
                        CategoriaId = categoria.CategoriaId,
                        EsPrincipal = i == 0
                    });
                }
            }

            var tieneImagenes = !productoNuevo && await _db.ProductosImagenes
                .AnyAsync(pi => pi.ProductoId == producto.ProductoId, ct);

            if (!tieneImagenes)
            {
                for (var i = 0; i < def.Imagenes.Length; i++)
                {
                    producto.ProductosImagenes.Add(new ProductosImagenes
                    {
                        Url = def.Imagenes[i],
                        TextoAlternativo = $"{def.Nombre} - imagen {i + 1}",
                        Orden = (short)i,
                        EsPortada = i == 0
                    });
                }
            }

            foreach (var varDef in def.Variantes)
            {
                indiceCodigoBarras++;
                var variante = producto.Variantes.FirstOrDefault(v => v.Sku == varDef.Sku);
                var varianteNueva = variante is null;

                if (variante is null)
                {
                    variante = new ProductoVariante
                    {
                        Sku = varDef.Sku,
                        CodigoBarras = $"7790{indiceCodigoBarras:D9}",
                        Precio = varDef.Precio,
                        PrecioComparacion = varDef.PrecioComparacion,
                        PesoKg = varDef.PesoKg,
                        EsDefault = varDef.EsDefault,
                        Activa = true
                    };
                    producto.Variantes.Add(variante);
                }

                foreach (var (atributoNombre, valor) in varDef.Atributos)
                {
                    var atributo = _atributos[atributoNombre];
                    var asignado = !varianteNueva && await _db.VariantesAtributos
                        .AnyAsync(va => va.VarianteId == variante.VarianteId && va.AtributoId == atributo.AtributoId, ct);

                    if (!asignado)
                        variante.VariantesAtributos.Add(new VariantesAtributo { AtributoId = atributo.AtributoId, Valor = valor });
                }

                _variantes[varDef.Sku] = new VarianteInfo(variante, producto.Nombre, def.EmpresaCodigo, varDef.StockInicial);
            }

            await GuardarAsync(ct);
        }
    }

    // ═════════════════════════ InventarioCompra ═════════════════════════

    private async Task SeedInventarioAsync(CancellationToken ct)
    {
        var fechaIngreso = _ahora.AddDays(-60);

        foreach (var (sku, info) in _variantes)
        {
            var almacen = _almacenes[info.EmpresaCodigo];
            var existe = await _db.Inventarios
                .AnyAsync(i => i.AlmacenId == almacen.AlmacenId && i.VarianteId == info.Variante.VarianteId, ct);

            if (existe)
                continue;

            var inventario = new Inventario
            {
                AlmacenId = almacen.AlmacenId,
                VarianteId = info.Variante.VarianteId,
                StockDisponible = info.StockInicial,
                StockReservado = 0,
                StockMinimo = 5,
                ActualizadoEn = fechaIngreso
            };
            _db.Inventarios.Add(inventario);

            _db.MovimientosInventario.Add(new MovimientoInventario
            {
                Inventario = inventario,
                UsuarioId = _duenos[info.EmpresaCodigo].UsuarioId,
                TipoMovimiento = "ENTRADA",
                Cantidad = info.StockInicial,
                StockAnterior = 0,
                StockNuevo = info.StockInicial,
                ReferenciaTipo = RefTipoSeed,
                ReferenciaId = null,
                Motivo = $"Stock inicial de {info.NombreProducto} (SKU {sku})",
                CreadoEn = fechaIngreso
            });
        }

        await GuardarAsync(ct);
    }

    private async Task SeedCarritoYListaDeseosAsync(CancellationToken ct)
    {
        var comprador = _usuarios[EmailComprador1];

        // Solo se siembra si el comprador nunca tuvo carrito (no se re-crea tras un checkout real)
        var tuvoCarrito = await _db.Carritos.AnyAsync(c => c.UsuarioId == comprador.UsuarioId, ct);
        if (!tuvoCarrito)
        {
            var carrito = new Carrito
            {
                UsuarioId = comprador.UsuarioId,
                Estado = CarritoEstados.ACTIVO,
                CreadoEn = _ahora.AddDays(-1),
                ActualizadoEn = _ahora.AddHours(-3)
            };

            foreach (var (sku, cantidad) in CarritoComprador1)
            {
                carrito.Detalles.Add(new CarritoDetalle
                {
                    VarianteId = _variantes[sku].Variante.VarianteId,
                    Cantidad = cantidad,
                    AgregadoEn = _ahora.AddHours(-3)
                });
            }

            _db.Carritos.Add(carrito);
        }

        var tieneListaDeseos = await _db.ListasDeseos.AnyAsync(l => l.UsuarioId == comprador.UsuarioId, ct);
        if (!tieneListaDeseos)
        {
            foreach (var sku in ListaDeseosComprador1)
            {
                _db.ListasDeseos.Add(new ListaDeseo
                {
                    UsuarioId = comprador.UsuarioId,
                    VarianteId = _variantes[sku].Variante.VarianteId,
                    CreadoEn = _ahora.AddDays(-5)
                });
            }
        }

        await GuardarAsync(ct);
    }

    // ═════════════════════════ PedidosPromociones ═════════════════════════

    private async Task SeedEstadosYPromocionesAsync(CancellationToken ct)
    {
        foreach (var (codigo, nombre, orden) in EstadosPedido)
        {
            var estado = await _db.EstadosPedidos.FirstOrDefaultAsync(e => e.Codigo == codigo, ct);
            if (estado is null)
            {
                estado = new EstadoPedido
                {
                    Codigo = codigo,
                    Nombre = nombre,
                    Ambito = "AMBOS",
                    OrdenSecuencia = orden
                };
                _db.EstadosPedidos.Add(estado);
            }
            else if (estado.Ambito != "AMBOS")
            {
                _logger.LogWarning(
                    "El estado '{Codigo}' ya existe con ámbito '{Ambito}'. Se recomienda 'AMBOS' para el flujo completo.",
                    codigo, estado.Ambito);
            }

            _estados[codigo] = estado;
        }

        foreach (var def in Promociones)
        {
            var promo = await _db.Promociones.FirstOrDefaultAsync(p => p.CodigoCupon == def.Codigo, ct);
            if (promo is null)
            {
                promo = new Promocion
                {
                    TiendaId = def.EmpresaCodigo is null ? null : _tiendas[def.EmpresaCodigo].TiendaId,
                    Nombre = def.Nombre,
                    CodigoCupon = def.Codigo,
                    TipoDescuento = def.TipoDescuento,
                    ValorDescuento = def.ValorDescuento,
                    MontoMinimoCompra = def.MontoMinimoCompra,
                    FechaInicio = _ahora.Date.AddDays(-30),
                    FechaFin = _ahora.Date.AddYears(1),
                    UsosMaximos = def.UsosMaximos,
                    UsosActuales = 0,
                    Activa = true
                };
                _db.Promociones.Add(promo);
            }

            _promociones[def.Codigo] = promo;
        }

        await GuardarAsync(ct);
    }

    // ═════════════════════════ PagosEnvios ═════════════════════════

    private async Task SeedMetodosPagoAsync(CancellationToken ct)
    {
        foreach (var (codigo, nombre, proveedor) in MetodosPago)
        {
            var metodo = await _db.MetodosPago.FirstOrDefaultAsync(m => m.Codigo == codigo, ct);
            if (metodo is null)
            {
                metodo = new MetodoPago { Codigo = codigo, Nombre = nombre, Proveedor = proveedor, Activo = true };
                _db.MetodosPago.Add(metodo);
            }

            _metodosPago[codigo] = metodo;
        }

        await GuardarAsync(ct);
    }

    // ═════════════════════════ Pedidos históricos ═════════════════════════

    private async Task SeedPedidosHistoricosAsync(CancellationToken ct)
    {
        foreach (var def in PedidosHistoricos)
            await CrearPedidoHistoricoAsync(def, ct);
    }

    private async Task CrearPedidoHistoricoAsync(PedidoSeed def, CancellationToken ct)
    {
        if (await _db.Pedidos.AnyAsync(p => p.NumeroPedido == def.NumeroPedido, ct))
            return;

        // Validación previa de stock: si alguien consumió el stock, no se fuerza el pedido histórico
        foreach (var sub in def.Subpedidos)
        {
            foreach (var linea in sub.Lineas)
            {
                var inv = await ObtenerInventarioAsync(sub.EmpresaCodigo, linea.Sku, ct);
                if (inv.StockDisponible < linea.Cantidad)
                {
                    _logger.LogWarning(
                        "Pedido histórico {Numero} omitido: stock insuficiente para SKU {Sku}.",
                        def.NumeroPedido, linea.Sku);
                    return;
                }
            }
        }

        var comprador = _usuarios[def.EmailComprador];
        var direccion = _direccionesCompradores[def.EmailComprador];
        var metodoPago = _metodosPago[def.MetodoPagoCodigo];

        var estPendiente = _estados["PENDIENTE"];
        var estPagado = _estados["PAGADO"];
        var estTransito = _estados["EN_TRANSITO"];
        var estEntregado = _estados["ENTREGADO"];
        var estadoFinal = def.Entregado ? estEntregado : estPagado;

        var creadoEn = _ahora.AddDays(-def.DiasAtras);
        var fechaPago = creadoEn.AddMinutes(12);
        var fechaEtiqueta = creadoEn.AddHours(20);
        var fechaDespacho = creadoEn.AddDays(1);
        var fechaEntrega = creadoEn.AddDays(3);

        var pedido = new Pedido
        {
            NumeroPedido = def.NumeroPedido,
            UsuarioId = comprador.UsuarioId,
            EstadoId = estadoFinal.EstadoId,
            PromocionId = null,
            DireccionEnvio = CrearSnapshotDireccion(direccion),
            Moneda = Moneda,
            CreadoEn = creadoEn
        };

        var subpedidos = new List<(PedidoEmpresa Entidad, SubpedidoSeed Def)>();

        foreach (var subDef in def.Subpedidos)
        {
            var empresa = _empresas[subDef.EmpresaCodigo];
            var almacen = _almacenes[subDef.EmpresaCodigo];

            var subpedido = new PedidoEmpresa
            {
                TiendaId = _tiendas[subDef.EmpresaCodigo].TiendaId,
                EstadoId = estadoFinal.EstadoId,
                CostoEnvio = subDef.CostoEnvio,
                PorcentajeComisionAplicado = empresa.TasaComisionBase,
                CreadoEn = creadoEn
            };

            foreach (var linea in subDef.Lineas)
            {
                var info = _variantes[linea.Sku];
                var bruto = Math.Round(linea.Cantidad * info.Variante.Precio, 2, MidpointRounding.AwayFromZero);

                subpedido.Detalles.Add(new PedidoDetalle
                {
                    VarianteId = info.Variante.VarianteId,
                    AlmacenId = almacen.AlmacenId,
                    NombreProducto = info.NombreProducto,
                    Sku = info.Variante.Sku,
                    Cantidad = linea.Cantidad,
                    PrecioUnitario = info.Variante.Precio,
                    DescuentoLinea = 0.00m,
                    ImpuestoLinea = 0.00m,
                    SubtotalLinea = bruto
                });
            }

            PedidosPromocionesHelper.RecalcularMontosSubpedido(subpedido);

            if (subDef.CuponTienda is not null)
            {
                var promo = _promociones[subDef.CuponTienda];
                subpedido.PromocionTiendaId = promo.PromocionId;
                subpedido.Descuento = PedidosPromocionesHelper.CalcularDescuentoPromocion(
                    promo,
                    subpedido.Subtotal,
                    subpedido.CostoEnvio);
                PedidosPromocionesHelper.RecalcularMontosSubpedido(subpedido);
                promo.UsosActuales += 1;
            }

            pedido.PedidosEmpresas.Add(subpedido);
            subpedidos.Add((subpedido, subDef));
        }

        pedido.Subtotal = pedido.PedidosEmpresas.Sum(s => s.Subtotal);
        pedido.DescuentoTotal = pedido.PedidosEmpresas.Sum(s => s.Descuento);
        pedido.CostoEnvioTotal = pedido.PedidosEmpresas.Sum(s => s.CostoEnvio);
        pedido.ImpuestosTotal = pedido.PedidosEmpresas.Sum(s => s.Impuestos);
        pedido.TotalGeneral = Math.Round(
            Math.Max(0.00m, pedido.Subtotal + pedido.CostoEnvioTotal - pedido.DescuentoTotal) + pedido.ImpuestosTotal,
            2,
            MidpointRounding.AwayFromZero);

        _db.Pedidos.Add(pedido);
        await GuardarAsync(ct);

        // Historial global del pedido
        AgregarHistorial(pedido.PedidoId, null, null, estPendiente, comprador.UsuarioId,
            "Pedido creado desde el carrito con reserva de stock.", creadoEn);
        AgregarHistorial(pedido.PedidoId, null, estPendiente, estPagado, comprador.UsuarioId,
            $"Pago {def.TransaccionExternaId} capturado por {metodoPago.Nombre}.", fechaPago);

        if (def.Entregado)
        {
            AgregarHistorial(pedido.PedidoId, null, estPagado, estTransito, null,
                "Todos los envíos del pedido fueron despachados.", fechaDespacho);
            AgregarHistorial(pedido.PedidoId, null, estTransito, estEntregado, null,
                "Todos los sub-pedidos fueron entregados.", fechaEntrega);
        }

        // Pago capturado por el total exacto del pedido
        _db.Pagos.Add(new Pago
        {
            PedidoId = pedido.PedidoId,
            MetodoPagoId = metodoPago.MetodoPagoId,
            TransaccionExternaId = def.TransaccionExternaId,
            Monto = pedido.TotalGeneral,
            Moneda = Moneda,
            EstadoPago = "CAPTURADO",
            RespuestaPasarela = JsonSerializer.Serialize(new
            {
                proveedor = metodoPago.Proveedor,
                transaccion_id = def.TransaccionExternaId,
                estado = "approved",
                codigo_autorizacion = $"AUT-{pedido.PedidoId:D6}",
                monto = pedido.TotalGeneral,
                moneda = Moneda,
                origen = "seeding"
            }),
            FechaPago = fechaPago
        });

        foreach (var (subpedido, subDef) in subpedidos)
        {
            var dueno = _duenos[subDef.EmpresaCodigo];
            var almacen = _almacenes[subDef.EmpresaCodigo];

            AgregarHistorial(pedido.PedidoId, subpedido.PedidoEmpresaId, null, estPendiente, comprador.UsuarioId,
                "Sub-pedido creado con stock reservado.", creadoEn);
            AgregarHistorial(pedido.PedidoId, subpedido.PedidoEmpresaId, estPendiente, estPagado, comprador.UsuarioId,
                "Pago confirmado para el sub-pedido.", fechaPago);

            // Ledger de inventario coherente con OrderWorkflowService (RESERVA [+ DESPACHO])
            foreach (var detalle in subpedido.Detalles)
            {
                var inventario = await ObtenerInventarioAsync(subDef.EmpresaCodigo, detalle.Sku, ct);
                var stockAnterior = inventario.StockDisponible;
                inventario.StockDisponible -= detalle.Cantidad;

                _db.MovimientosInventario.Add(new MovimientoInventario
                {
                    InventarioId = inventario.InventarioId,
                    UsuarioId = comprador.UsuarioId,
                    TipoMovimiento = "RESERVA",
                    Cantidad = detalle.Cantidad,
                    StockAnterior = stockAnterior,
                    StockNuevo = inventario.StockDisponible,
                    ReferenciaTipo = OrderWorkflowService.RefTipoPedidoEmpresa,
                    ReferenciaId = subpedido.PedidoEmpresaId,
                    Motivo = $"Reserva por pedido {def.NumeroPedido} (SKU {detalle.Sku})",
                    CreadoEn = creadoEn
                });

                if (def.Entregado)
                {
                    _db.MovimientosInventario.Add(new MovimientoInventario
                    {
                        InventarioId = inventario.InventarioId,
                        UsuarioId = dueno.UsuarioId,
                        TipoMovimiento = "DESPACHO",
                        Cantidad = detalle.Cantidad,
                        StockAnterior = inventario.StockDisponible,
                        StockNuevo = inventario.StockDisponible,
                        ReferenciaTipo = OrderWorkflowService.RefTipoPedidoEmpresa,
                        ReferenciaId = subpedido.PedidoEmpresaId,
                        Motivo = $"Despacho de reserva por envío del pedido {def.NumeroPedido}",
                        CreadoEn = fechaDespacho
                    });
                    inventario.ActualizadoEn = fechaDespacho;
                }
                else
                {
                    inventario.StockReservado += detalle.Cantidad;
                    inventario.ActualizadoEn = creadoEn;
                }
            }

            var numeroGuia = $"{def.NumeroPedido}-{subDef.EmpresaCodigo}";
            var envio = new Envio
            {
                PedidoEmpresaId = subpedido.PedidoEmpresaId,
                AlmacenOrigenId = almacen.AlmacenId,
                Transportadora = "Envíos Rápidos Bolivia",
                NumeroGuia = numeroGuia,
                UrlRastreo = $"https://tracking.enviosrapidos.test/{numeroGuia}",
                CostoEnvio = subpedido.CostoEnvio,
                EstadoEnvio = def.Entregado ? "ENTREGADO" : "ETIQUETA_CREADA",
                FechaDespacho = def.Entregado ? fechaDespacho : null,
                FechaEstimadaEntrega = DateOnly.FromDateTime(def.Entregado ? creadoEn.AddDays(4) : _ahora.AddDays(3)),
                FechaEntregaReal = def.Entregado ? fechaEntrega : null
            };

            envio.Seguimientos.Add(new SeguimientoEnvio
            {
                Estado = "ETIQUETA_CREADA",
                Ubicacion = almacen.Nombre,
                Descripcion = "Etiqueta de envío generada; el paquete está en preparación.",
                FechaEvento = fechaEtiqueta
            });

            if (def.Entregado)
            {
                envio.Seguimientos.Add(new SeguimientoEnvio
                {
                    Estado = "EN_TRANSITO",
                    Ubicacion = "Centro de distribución Envíos Rápidos",
                    Descripcion = "Paquete despachado desde el almacén y en camino al destino.",
                    FechaEvento = fechaDespacho
                });
                envio.Seguimientos.Add(new SeguimientoEnvio
                {
                    Estado = "ENTREGADO",
                    Ubicacion = direccion.Ciudad,
                    Descripcion = "Paquete entregado al destinatario.",
                    FechaEvento = fechaEntrega
                });

                AgregarHistorial(pedido.PedidoId, subpedido.PedidoEmpresaId, estPagado, estTransito, dueno.UsuarioId,
                    $"Envío {numeroGuia} despachado (EN_TRANSITO).", fechaDespacho);
                AgregarHistorial(pedido.PedidoId, subpedido.PedidoEmpresaId, estTransito, estEntregado, dueno.UsuarioId,
                    $"Envío {numeroGuia} entregado.", fechaEntrega);
            }

            _db.Envios.Add(envio);
        }

        await GuardarAsync(ct);
    }

    private Task<Inventario> ObtenerInventarioAsync(string empresaCodigo, string sku, CancellationToken ct)
    {
        var almacenId = _almacenes[empresaCodigo].AlmacenId;
        var varianteId = _variantes[sku].Variante.VarianteId;
        return _db.Inventarios.FirstAsync(i => i.AlmacenId == almacenId && i.VarianteId == varianteId, ct);
    }

    private void AgregarHistorial(
        long pedidoId,
        long? pedidoEmpresaId,
        EstadoPedido? anterior,
        EstadoPedido nuevo,
        long? usuarioId,
        string comentario,
        DateTime fecha)
    {
        _db.HistorialPedidos.Add(new HistorialPedido
        {
            PedidoId = pedidoId,
            PedidoEmpresaId = pedidoEmpresaId,
            EstadoAnteriorId = anterior?.EstadoId,
            EstadoNuevoId = nuevo.EstadoId,
            UsuarioCambioId = usuarioId,
            Comentario = comentario,
            FechaCambio = fecha
        });
    }

    private static string CrearSnapshotDireccion(Direccion d) =>
        JsonSerializer.Serialize(new
        {
            direccion_id = d.DireccionId,
            alias = d.Alias,
            pais_iso = d.PaisIso,
            departamento_estado = d.DepartamentoEstado,
            ciudad = d.Ciudad,
            codigo_postal = d.CodigoPostal,
            linea_direccion_1 = d.LineaDireccion1,
            linea_direccion_2 = d.LineaDireccion2,
            referencia = d.Referencia,
            latitud = d.Latitud,
            longitud = d.Longitud
        });

    // ═════════════════════════ Utilidades ═════════════════════════

    private async Task GuardarAsync(CancellationToken ct)
    {
        _insertados += _db.ChangeTracker.Entries().Count(e => e.State == EntityState.Added);
        await _db.SaveChangesAsync(ct);
    }

    private async Task LogResumenAsync(CancellationToken ct)
    {
        _logger.LogInformation(
            "Seeding completado. Registros nuevos insertados en esta ejecución: {Insertados}.",
            _insertados);

        _logger.LogInformation(
            "Totales en BD => Usuarios: {Usuarios}, Roles: {Roles}, Permisos: {Permisos}, Empresas: {Empresas}, Tiendas: {Tiendas}, " +
            "Productos: {Productos}, Variantes: {Variantes}, Inventarios: {Inventarios}, Movimientos: {Movimientos}, " +
            "Promociones: {Promociones}, Pedidos: {Pedidos}, Pagos: {Pagos}, Envíos: {Envios}, Seguimientos: {Seguimientos}.",
            await _db.Usuarios.CountAsync(ct),
            await _db.Roles.CountAsync(ct),
            await _db.Permisos.CountAsync(ct),
            await _db.Empresas.CountAsync(ct),
            await _db.Tiendas.CountAsync(ct),
            await _db.Productos.CountAsync(ct),
            await _db.ProductosVariantes.CountAsync(ct),
            await _db.Inventarios.CountAsync(ct),
            await _db.MovimientosInventario.CountAsync(ct),
            await _db.Promociones.CountAsync(ct),
            await _db.Pedidos.CountAsync(ct),
            await _db.Pagos.CountAsync(ct),
            await _db.Envios.CountAsync(ct),
            await _db.SeguimientosEnvios.CountAsync(ct));
    }
}
