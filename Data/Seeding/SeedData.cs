namespace Backend.Data.Seeding;

/// <summary>
/// Catálogo estático de datos ficticios coherentes usados por <see cref="DataSeederRunner"/>.
/// </summary>
internal static class SeedData
{
    // ───────────────────────── Credenciales de prueba ─────────────────────────
    public const string EmailAdmin = "admin@marketplace.test";
    public const string EmailVendedorTech = "vendedor.tech@marketplace.test";
    public const string EmailVendedorModa = "vendedor.moda@marketplace.test";
    public const string EmailGestorTech = "gestor.tech@marketplace.test";
    public const string EmailComprador1 = "comprador1@marketplace.test";
    public const string EmailComprador2 = "comprador2@marketplace.test";

    public const string PasswordAdmin = "Admin123!";
    public const string PasswordVendedor = "Vendedor123!";
    public const string PasswordGestor = "Gestor123!";
    public const string PasswordComprador = "Comprador123!";

    public const string EmpresaTech = "TECH";
    public const string EmpresaModa = "MODA";

    public const string Moneda = "USD";

    // ───────────────────────── UsuariosSeguridad ─────────────────────────
    public static readonly (string Nombre, string Ambito, string Descripcion)[] Roles =
    [
        ("ADMIN", "PLATAFORMA", "Administrador de la plataforma con acceso total."),
        ("COMPRADOR", "PLATAFORMA", "Cliente comprador del marketplace."),
        ("DUENO_EMPRESA", "EMPRESA", "Dueño o representante legal de una empresa vendedora."),
        ("GESTOR_TIENDA", "EMPRESA", "Gestiona catálogo, inventario, pedidos y envíos de la tienda.")
    ];

    public static readonly (string Codigo, string Modulo, string Descripcion)[] Permisos =
    [
        ("usuarios.gestionar", "UsuariosSeguridad", "Crear, editar y suspender usuarios."),
        ("roles.gestionar", "UsuariosSeguridad", "Administrar roles y permisos."),
        ("auditoria.ver", "UsuariosSeguridad", "Consultar la bitácora de auditoría."),
        ("empresas.verificar", "EmpresasTiendas", "Verificar empresas y revisar documentos."),
        ("empresa.gestionar", "EmpresasTiendas", "Administrar datos, sucursales y almacenes de la empresa."),
        ("tienda.gestionar", "EmpresasTiendas", "Administrar la tienda y su configuración."),
        ("catalogo.ver", "Catalogo", "Consultar productos publicados."),
        ("catalogo.gestionar", "Catalogo", "Crear y editar productos, variantes e imágenes."),
        ("inventario.gestionar", "InventarioCompra", "Registrar movimientos y ajustar stock."),
        ("carrito.gestionar", "InventarioCompra", "Gestionar carrito y lista de deseos."),
        ("pedidos.crear", "PedidosPromociones", "Realizar pedidos y checkout."),
        ("pedidos.gestionar_tienda", "PedidosPromociones", "Gestionar sub-pedidos de la tienda."),
        ("promociones.gestionar", "PedidosPromociones", "Crear y editar promociones y cupones."),
        ("pagos.realizar", "PagosEnvios", "Registrar pagos de pedidos propios."),
        ("pagos.gestionar", "PagosEnvios", "Administrar pagos y métodos de pago."),
        ("envios.gestionar", "PagosEnvios", "Crear envíos y registrar su seguimiento.")
    ];

    public static readonly Dictionary<string, string[]> PermisosPorRol = new()
    {
        ["ADMIN"] = Permisos.Select(p => p.Codigo).ToArray(),
        ["COMPRADOR"] = ["catalogo.ver", "carrito.gestionar", "pedidos.crear", "pagos.realizar"],
        ["DUENO_EMPRESA"] =
        [
            "empresa.gestionar", "tienda.gestionar", "catalogo.ver", "catalogo.gestionar",
            "inventario.gestionar", "pedidos.gestionar_tienda", "promociones.gestionar", "envios.gestionar"
        ],
        ["GESTOR_TIENDA"] =
        [
            "tienda.gestionar", "catalogo.ver", "catalogo.gestionar", "inventario.gestionar",
            "pedidos.gestionar_tienda", "envios.gestionar"
        ]
    };

    public sealed record UsuarioSeed(
        string Email,
        string Password,
        string Nombres,
        string Apellidos,
        string Telefono,
        string? RolPlataforma);

    public static readonly UsuarioSeed[] Usuarios =
    [
        new(EmailAdmin, PasswordAdmin, "Andrea", "Salazar Rojas", "+591 70000001", "ADMIN"),
        new(EmailVendedorTech, PasswordVendedor, "Carlos", "Mendoza Vaca", "+591 70000002", null),
        new(EmailVendedorModa, PasswordVendedor, "Lucía", "Fernández Paz", "+591 70000003", null),
        new(EmailGestorTech, PasswordGestor, "Diego", "Rivero Suárez", "+591 70000004", null),
        new(EmailComprador1, PasswordComprador, "María", "Gutiérrez López", "+591 70000005", "COMPRADOR"),
        new(EmailComprador2, PasswordComprador, "Jorge", "Quiroga Antelo", "+591 70000006", "COMPRADOR")
    ];

    public sealed record DireccionSeed(
        string Alias,
        string DepartamentoEstado,
        string Ciudad,
        string CodigoPostal,
        string LineaDireccion1,
        string? LineaDireccion2,
        string? Referencia,
        decimal Latitud,
        decimal Longitud);

    public static readonly Dictionary<string, DireccionSeed> DireccionesCompradores = new(StringComparer.OrdinalIgnoreCase)
    {
        [EmailComprador1] = new(
            "Casa",
            "Santa Cruz",
            "Santa Cruz de la Sierra",
            "0000",
            "Av. San Martín #1450, Barrio Equipetrol",
            "Edificio Torre Sol, Piso 6, Dpto. 6B",
            "A media cuadra del Parque Urbano",
            -17.765480m,
            -63.197630m),
        [EmailComprador2] = new(
            "Departamento",
            "La Paz",
            "La Paz",
            "0000",
            "Calle 21 de Calacoto #8120",
            "Condominio Los Pinos, Bloque C",
            "Frente a la plaza principal de Calacoto",
            -16.540170m,
            -68.077320m)
    };

    // ───────────────────────── EmpresasTiendas ─────────────────────────
    public sealed record EmpresaSeed(
        string Codigo,
        string RazonSocial,
        string NombreComercial,
        string IdentificacionFiscal,
        string EmailCorporativo,
        string TelefonoCorporativo,
        decimal TasaComisionBase,
        string EmailDueno,
        string? EmailGestor,
        DireccionSeed Direccion,
        string CodigoSucursal,
        string NombreSucursal,
        string CodigoAlmacen,
        string NombreAlmacen,
        string TiendaSlug,
        string TiendaNombre,
        string TiendaDescripcion,
        string TiendaLogoUrl,
        string TiendaBannerUrl,
        string PoliticaDevoluciones,
        int TiempoPreparacionHoras,
        decimal CalificacionPromedio);

    public static readonly EmpresaSeed[] Empresas =
    [
        new(
            EmpresaTech,
            "TecnoAndina Soluciones S.R.L.",
            "TecnoAndina",
            "1023456021",
            "contacto@tecnoandina.test",
            "+591 3 3456789",
            8.00m,
            EmailVendedorTech,
            EmailGestorTech,
            new DireccionSeed(
                "Casa matriz TecnoAndina",
                "Santa Cruz",
                "Santa Cruz de la Sierra",
                "0000",
                "Av. Cristo Redentor #2450, entre 4to y 5to anillo",
                "Parque Empresarial Norte, Galpón 12",
                "Frente al Ventura Mall",
                -17.752010m,
                -63.174520m),
            "SUC-SCZ-01",
            "Sucursal Central Santa Cruz",
            "ALM-SCZ-01",
            "Almacén Central Santa Cruz",
            "tecnoandina-store",
            "TecnoAndina Store",
            "Tecnología original con garantía oficial: smartphones, laptops, audio y accesorios con envío a todo el país.",
            "https://picsum.photos/seed/tecnoandina-logo/300/300",
            "https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=1600&q=80",
            "Aceptamos devoluciones dentro de los 10 días posteriores a la entrega, con el producto sellado o sin uso y su empaque original. La garantía oficial cubre 12 meses por defectos de fábrica.",
            24,
            4.80m),
        new(
            EmpresaModa,
            "Casa & Estilo Importaciones S.R.L.",
            "Casa & Estilo",
            "2034567018",
            "ventas@casayestilo.test",
            "+591 2 2789456",
            12.00m,
            EmailVendedorModa,
            null,
            new DireccionSeed(
                "Showroom Casa & Estilo",
                "Cochabamba",
                "Cochabamba",
                "0000",
                "Av. América Este #745, Zona Queru Queru",
                "Local 3, Planta Baja",
                "A dos cuadras de la Plaza Quintanilla",
                -17.373210m,
                -66.150940m),
            "SUC-CBBA-01",
            "Showroom Cochabamba",
            "ALM-CBBA-01",
            "Depósito Central Cochabamba",
            "casa-estilo",
            "Casa & Estilo",
            "Moda urbana y artículos para el hogar con diseño contemporáneo, materiales de calidad y precios justos.",
            "https://picsum.photos/seed/casa-estilo-logo/300/300",
            "https://images.unsplash.com/photo-1441986300917-64674bd600d8?auto=format&fit=crop&w=1600&q=80",
            "Cambios de talla y devoluciones dentro de los 15 días posteriores a la entrega, con etiquetas originales y sin uso.",
            48,
            4.60m)
    ];

    // ───────────────────────── Catálogo ─────────────────────────
    public static readonly (string Nombre, string Slug)[] Marcas =
    [
        ("NovaTech", "novatech"),
        ("AuraSound", "aurasound"),
        ("Voltix", "voltix"),
        ("UrbanThread", "urbanthread"),
        ("Lumina Home", "lumina-home"),
        ("Hogaria", "hogaria")
    ];

    /// <summary>Ordenadas de forma que el padre siempre aparezca antes que sus hijos.</summary>
    public static readonly (string Slug, string Nombre, string? PadreSlug)[] Categorias =
    [
        ("tecnologia", "Tecnología", null),
        ("moda", "Moda", null),
        ("hogar", "Hogar", null),
        ("smartphones", "Smartphones", "tecnologia"),
        ("laptops", "Laptops", "tecnologia"),
        ("audio", "Audio", "tecnologia"),
        ("accesorios-tecnologia", "Accesorios y Wearables", "tecnologia"),
        ("camisetas", "Camisetas", "moda"),
        ("calzado", "Calzado", "moda"),
        ("abrigos", "Abrigos y Chaquetas", "moda"),
        ("decoracion", "Decoración e Iluminación", "hogar"),
        ("cocina", "Cocina", "hogar"),
        ("dormitorio", "Dormitorio", "hogar")
    ];

    public const string AtrColor = "Color";
    public const string AtrTalla = "Talla";
    public const string AtrCapacidad = "Capacidad";
    public const string AtrTamano = "Tamaño";

    public static readonly (string Nombre, string TipoDato, string? UnidadMedida)[] Atributos =
    [
        (AtrColor, "TEXTO", null),
        (AtrTalla, "TEXTO", null),
        (AtrCapacidad, "NUMERO", "GB"),
        (AtrTamano, "TEXTO", null)
    ];

    public sealed record VarianteSeed(
        string Sku,
        decimal Precio,
        decimal? PrecioComparacion,
        decimal PesoKg,
        bool EsDefault,
        int StockInicial,
        (string Atributo, string Valor)[] Atributos);

    public sealed record ProductoSeed(
        string EmpresaCodigo,
        string MarcaSlug,
        string Nombre,
        string Slug,
        string DescripcionCorta,
        string DescripcionLarga,
        string[] CategoriaSlugs,
        string[] Imagenes,
        VarianteSeed[] Variantes);

    private static string Unsplash(string photoId) =>
        $"https://images.unsplash.com/photo-{photoId}?auto=format&fit=crop&w=800&q=80";

    private static string Picsum(string seed) =>
        $"https://picsum.photos/seed/{seed}/800/800";

    public static readonly ProductoSeed[] Productos =
    [
        // ─────────────── TecnoAndina Store ───────────────
        new(
            EmpresaTech, "novatech",
            "Smartphone NovaTech X12",
            "smartphone-novatech-x12",
            "Pantalla AMOLED de 6,5\" a 120 Hz, cámara triple de 50 MP y batería de 5000 mAh con carga rápida de 45 W.",
            "El NovaTech X12 combina rendimiento y autonomía: procesador octa-core de 4 nm, 8 GB de RAM, pantalla AMOLED FHD+ de 6,5 pulgadas a 120 Hz y un sistema de cámara triple de 50 MP con estabilización óptica. Su batería de 5000 mAh ofrece hasta dos días de uso y se recarga al 70% en 30 minutos. Incluye certificación IP68, NFC y 5G.",
            ["smartphones", "tecnologia"],
            [Unsplash("1511707171634-5f897ff02aa9"), Picsum("novatech-x12-detalle")],
            [
                new("NT-X12-128-NEG", 499.00m, 549.00m, 0.190m, true, 40, [(AtrCapacidad, "128"), (AtrColor, "Negro")]),
                new("NT-X12-256-AZL", 579.00m, 629.00m, 0.190m, false, 25, [(AtrCapacidad, "256"), (AtrColor, "Azul")])
            ]),
        new(
            EmpresaTech, "novatech",
            "Laptop NovaTech Air 14",
            "laptop-novatech-air-14",
            "Ultraliviana de 1,35 kg con pantalla 2.8K de 14\", 16 GB de RAM y hasta 14 horas de batería.",
            "La NovaTech Air 14 está pensada para trabajar y estudiar en movimiento: chasis de aluminio de 1,35 kg, pantalla 2.8K de 14 pulgadas con 100% sRGB, procesador de última generación, 16 GB de RAM LPDDR5 y almacenamiento SSD NVMe. Teclado retroiluminado, lector de huellas, Wi-Fi 6E y dos puertos USB-C con carga.",
            ["laptops", "tecnologia"],
            [Unsplash("1496181133206-80ce9b88a853"), Picsum("novatech-air14-detalle")],
            [
                new("NT-AIR14-512-PLT", 899.00m, 999.00m, 1.350m, true, 15, [(AtrCapacidad, "512"), (AtrColor, "Plata")]),
                new("NT-AIR14-1TB-GRS", 1099.00m, 1199.00m, 1.350m, false, 10, [(AtrCapacidad, "1024"), (AtrColor, "Gris Espacial")])
            ]),
        new(
            EmpresaTech, "aurasound",
            "Auriculares AuraSound Pro ANC",
            "auriculares-aurasound-pro-anc",
            "Cancelación activa de ruido híbrida, 40 horas de autonomía y audio de alta resolución con Bluetooth 5.3.",
            "Sumergite en tu música con los AuraSound Pro ANC: drivers de 40 mm, cancelación activa de ruido híbrida con modo ambiente, hasta 40 horas de reproducción y carga rápida (10 minutos = 5 horas). Conexión multipunto Bluetooth 5.3, micrófonos con reducción de ruido para llamadas y almohadillas de espuma viscoelástica.",
            ["audio", "tecnologia"],
            [Unsplash("1505740420928-5e560c06d30e"), Picsum("aurasound-pro-anc-detalle")],
            [
                new("AS-PROANC-NEG", 149.00m, 179.00m, 0.250m, true, 60, [(AtrColor, "Negro")]),
                new("AS-PROANC-BLA", 149.00m, 179.00m, 0.250m, false, 45, [(AtrColor, "Blanco")])
            ]),
        new(
            EmpresaTech, "voltix",
            "Smartwatch Voltix Fit 3",
            "smartwatch-voltix-fit-3",
            "Monitoreo de ritmo cardíaco, SpO2 y sueño, GPS integrado y hasta 10 días de batería.",
            "El Voltix Fit 3 te acompaña en cada entrenamiento: pantalla AMOLED de 1,43\", más de 100 modos deportivos, GPS de doble banda, monitoreo continuo de frecuencia cardíaca, oxígeno en sangre y estrés. Resistente al agua 5 ATM, notificaciones inteligentes y hasta 10 días de autonomía.",
            ["accesorios-tecnologia", "tecnologia"],
            [Unsplash("1546868871-7041f2a55e12"), Picsum("voltix-fit3-detalle")],
            [
                new("VX-FIT3-NEG", 129.00m, 149.00m, 0.050m, true, 50, [(AtrColor, "Negro")]),
                new("VX-FIT3-ROS", 129.00m, 149.00m, 0.050m, false, 30, [(AtrColor, "Rosa")])
            ]),
        new(
            EmpresaTech, "voltix",
            "Teclado Mecánico Voltix K7",
            "teclado-mecanico-voltix-k7",
            "Teclado mecánico 75% hot-swap con switches lineales, retroiluminación RGB y conexión triple modo.",
            "El Voltix K7 ofrece una experiencia de escritura premium: formato compacto 75%, switches lineales pre-lubricados intercambiables en caliente, keycaps PBT doble inyección y retroiluminación RGB por tecla. Se conecta por USB-C, Bluetooth 5.1 o receptor 2.4 GHz, con batería de 4000 mAh.",
            ["accesorios-tecnologia", "tecnologia"],
            [Unsplash("1587829741301-dc798b83add3"), Picsum("voltix-k7-detalle")],
            [
                new("VX-K7-NEG", 89.00m, null, 0.900m, true, 35, [(AtrColor, "Negro")]),
                new("VX-K7-BLA", 94.00m, null, 0.900m, false, 20, [(AtrColor, "Blanco")])
            ]),
        new(
            EmpresaTech, "aurasound",
            "Parlante Bluetooth AuraSound Boom",
            "parlante-bluetooth-aurasound-boom",
            "Sonido 360° de 20 W con graves profundos, resistencia IP67 y 16 horas de reproducción.",
            "Llevá la fiesta a cualquier lugar con el AuraSound Boom: sonido envolvente de 360° y 20 W, radiadores pasivos para graves potentes, certificación IP67 contra polvo y agua, y hasta 16 horas de batería. Permite emparejar dos parlantes en modo estéreo.",
            ["audio", "tecnologia"],
            [Unsplash("1608043152269-423dbba4e7e1"), Picsum("aurasound-boom-detalle")],
            [
                new("AS-BOOM-AZL", 69.00m, 79.00m, 0.600m, true, 55, [(AtrColor, "Azul")]),
                new("AS-BOOM-NEG", 69.00m, 79.00m, 0.600m, false, 40, [(AtrColor, "Negro")])
            ]),

        // ─────────────── Casa & Estilo ───────────────
        new(
            EmpresaModa, "urbanthread",
            "Camiseta Algodón Orgánico UrbanThread",
            "camiseta-algodon-organico-urbanthread",
            "Camiseta unisex de algodón 100% orgánico, corte regular y tejido suave de 180 g/m².",
            "Básico infaltable: camiseta UrbanThread confeccionada en algodón orgánico certificado de 180 g/m², cuello redondo reforzado y costuras dobles. Corte regular unisex que mantiene su forma y color lavado tras lavado.",
            ["camisetas", "moda"],
            [Unsplash("1521572163474-6864f9cf17ab"), Picsum("urbanthread-tee-detalle")],
            [
                new("UT-TEE-BLA-M", 19.90m, 24.90m, 0.200m, true, 80, [(AtrTalla, "M"), (AtrColor, "Blanco")]),
                new("UT-TEE-BLA-L", 19.90m, 24.90m, 0.210m, false, 70, [(AtrTalla, "L"), (AtrColor, "Blanco")]),
                new("UT-TEE-NEG-M", 19.90m, 24.90m, 0.200m, false, 75, [(AtrTalla, "M"), (AtrColor, "Negro")])
            ]),
        new(
            EmpresaModa, "urbanthread",
            "Zapatillas Urbanas UrbanThread Street",
            "zapatillas-urbanas-urbanthread-street",
            "Zapatillas urbanas con capellada de malla transpirable y suela de espuma amortiguada.",
            "Las UrbanThread Street combinan estilo y comodidad para el día a día: capellada de malla técnica transpirable, plantilla de memory foam extraíble y suela de goma con espuma EVA para una pisada amortiguada y ligera.",
            ["calzado", "moda"],
            [Unsplash("1542291026-7eec264c27ff"), Picsum("urbanthread-street-detalle")],
            [
                new("UT-STREET-40", 79.00m, 95.00m, 0.800m, true, 30, [(AtrTalla, "40"), (AtrColor, "Rojo")]),
                new("UT-STREET-42", 79.00m, 95.00m, 0.850m, false, 35, [(AtrTalla, "42"), (AtrColor, "Rojo")])
            ]),
        new(
            EmpresaModa, "urbanthread",
            "Chaqueta Biker UrbanThread",
            "chaqueta-biker-urbanthread",
            "Chaqueta estilo biker en eco-cuero con forro acolchado y cierres metálicos.",
            "Un clásico atemporal: chaqueta biker UrbanThread en eco-cuero de alta resistencia, forro interior acolchado, cierre asimétrico metálico y bolsillos con cremallera. Ideal para las noches frescas de la ciudad.",
            ["abrigos", "moda"],
            [Unsplash("1551028719-00167b16eac5"), Picsum("urbanthread-biker-detalle")],
            [
                new("UT-BIKER-M", 59.00m, 75.00m, 0.900m, true, 25, [(AtrTalla, "M"), (AtrColor, "Negro")]),
                new("UT-BIKER-L", 59.00m, 75.00m, 0.950m, false, 20, [(AtrTalla, "L"), (AtrColor, "Negro")])
            ]),
        new(
            EmpresaModa, "lumina-home",
            "Lámpara de Mesa Nórdica Lumina",
            "lampara-mesa-nordica-lumina",
            "Lámpara de mesa de diseño nórdico con base de madera de pino y pantalla de lino.",
            "Aportá calidez a cualquier ambiente con la lámpara Lumina Nórdica: base torneada en madera de pino natural, pantalla de lino texturizado y cable textil de 1,8 m con interruptor. Compatible con focos LED E27 de hasta 40 W.",
            ["decoracion", "hogar"],
            [Unsplash("1507473885765-e6ed057f782c"), Picsum("lumina-nordica-detalle")],
            [
                new("LM-NORD-BLA", 45.00m, 55.00m, 1.200m, true, 25, [(AtrColor, "Blanco")]),
                new("LM-NORD-NEG", 45.00m, 55.00m, 1.200m, false, 18, [(AtrColor, "Negro")])
            ]),
        new(
            EmpresaModa, "hogaria",
            "Set de Sartenes Antiadherentes Hogaria",
            "set-sartenes-antiadherentes-hogaria",
            "Sartenes de aluminio forjado con recubrimiento cerámico libre de PFOA, aptas para inducción.",
            "Cociná más sano con el set Hogaria: sartenes de aluminio forjado con recubrimiento cerámico antiadherente libre de PFOA y PTFE, base apta para todo tipo de cocinas incluida inducción y mangos ergonómicos de tacto frío.",
            ["cocina", "hogar"],
            [Unsplash("1556911220-bff31c812dba"), Picsum("hogaria-sartenes-detalle")],
            [
                new("HG-SART-3P", 69.00m, 85.00m, 2.500m, true, 20, [(AtrTamano, "3 piezas")]),
                new("HG-SART-5P", 99.00m, 120.00m, 3.800m, false, 12, [(AtrTamano, "5 piezas")])
            ]),
        new(
            EmpresaModa, "hogaria",
            "Juego de Sábanas Percal Hogaria",
            "juego-sabanas-percal-hogaria",
            "Juego de sábanas de percal 200 hilos, 100% algodón, con sábana ajustable y fundas.",
            "Descansá mejor con las sábanas Hogaria de percal de 200 hilos en algodón 100%: tacto fresco y suave, sábana ajustable con elástico perimetral para colchones de hasta 30 cm y dos fundas de almohada incluidas.",
            ["dormitorio", "hogar"],
            [Unsplash("1522771739844-6a9f6d5f14af"), Picsum("hogaria-sabanas-detalle")],
            [
                new("HG-SAB-2P", 49.00m, 59.00m, 1.100m, true, 30, [(AtrTamano, "2 plazas")]),
                new("HG-SAB-QN", 59.00m, 69.00m, 1.300m, false, 22, [(AtrTamano, "Queen")])
            ])
    ];

    // ───────────────────────── PedidosPromociones ─────────────────────────
    public static readonly (string Codigo, string Nombre, short Orden)[] EstadosPedido =
    [
        ("PENDIENTE", "Pendiente de pago", 1),
        ("PAGADO", "Pagado", 2),
        ("EN_TRANSITO", "En tránsito", 4),
        ("ENTREGADO", "Entregado", 5),
        ("CANCELADO", "Cancelado", 9)
    ];

    public sealed record PromocionSeed(
        string Codigo,
        string Nombre,
        string? EmpresaCodigo,
        string TipoDescuento,
        decimal ValorDescuento,
        decimal MontoMinimoCompra,
        int UsosMaximos);

    public static readonly PromocionSeed[] Promociones =
    [
        new("BIENVENIDO10", "Bienvenida: 10% de descuento en tu compra", null, "PORCENTAJE", 10m, 50m, 1000),
        new("TECH15", "TecnoAndina: 15% en tecnología", EmpresaTech, "PORCENTAJE", 15m, 200m, 500),
        new("MODA10", "Casa & Estilo: 10% en moda y hogar", EmpresaModa, "PORCENTAJE", 10m, 40m, 500)
    ];

    // ───────────────────────── PagosEnvios ─────────────────────────
    public static readonly (string Codigo, string Nombre, string Proveedor)[] MetodosPago =
    [
        ("TARJETA", "Tarjeta de Crédito/Débito", "PasarelaDemo"),
        ("QR_BANCARIO", "QR Bancario", "QR Simple Interbancario"),
        ("TRANSFERENCIA", "Transferencia Bancaria", "Banco Demo")
    ];

    // ───────────────────────── Compras de ejemplo ─────────────────────────
    public static readonly (string Sku, int Cantidad)[] CarritoComprador1 =
    [
        ("AS-PROANC-NEG", 1),
        ("UT-TEE-BLA-M", 2)
    ];

    public static readonly string[] ListaDeseosComprador1 =
    [
        "NT-AIR14-1TB-GRS",
        "LM-NORD-NEG"
    ];

    public sealed record LineaPedidoSeed(string Sku, int Cantidad);

    public sealed record SubpedidoSeed(
        string EmpresaCodigo,
        decimal CostoEnvio,
        string? CuponTienda,
        LineaPedidoSeed[] Lineas);

    public sealed record PedidoSeed(
        string NumeroPedido,
        string EmailComprador,
        bool Entregado,
        int DiasAtras,
        string MetodoPagoCodigo,
        string TransaccionExternaId,
        SubpedidoSeed[] Subpedidos);

    public static readonly PedidoSeed[] PedidosHistoricos =
    [
        // Pedido multi-tienda ya ENTREGADO (stock reservado y luego despachado)
        new(
            "SEED-PED-0001",
            EmailComprador1,
            Entregado: true,
            DiasAtras: 20,
            "TARJETA",
            "SEED-TXN-0001",
            [
                new(EmpresaTech, 5.00m, null, [new("NT-X12-128-NEG", 1), new("VX-K7-NEG", 1)]),
                new(EmpresaModa, 4.00m, "MODA10", [new("UT-STREET-42", 1)])
            ]),
        // Pedido PAGADO pendiente de despacho (stock aún reservado; envío con etiqueta creada)
        new(
            "SEED-PED-0002",
            EmailComprador2,
            Entregado: false,
            DiasAtras: 2,
            "QR_BANCARIO",
            "SEED-TXN-0002",
            [
                new(EmpresaTech, 6.00m, "TECH15", [new("AS-PROANC-BLA", 1), new("VX-FIT3-NEG", 1)])
            ])
    ];
}
