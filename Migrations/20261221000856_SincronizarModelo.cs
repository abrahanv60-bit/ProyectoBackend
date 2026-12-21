using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class SincronizarModelo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_documentos_empresas_revisado_por",
                table: "documentos_empresas");

            migrationBuilder.DropForeignKey(
                name: "FK_envios_almacenes_almacen_origen_id",
                table: "envios");

            migrationBuilder.DropTable(
                name: "auditoria");

            migrationBuilder.AlterColumn<string>(
                name: "token_sesion",
                table: "carritos",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<string>(
                name: "estado",
                table: "carritos",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "ACTIVO",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<DateTime>(
                name: "actualizado_en",
                table: "carritos",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.CreateTable(
                name: "atributos",
                columns: table => new
                {
                    atributo_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    tipo_dato = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "TEXTO"),
                    unidad_medida = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_atributos", x => x.atributo_id);
                    table.CheckConstraint("ck_atributos_tipo_dato", "tipo_dato IN ('TEXTO', 'NUMERO', 'COLOR_HEX')");
                });

            migrationBuilder.CreateTable(
                name: "categorias",
                columns: table => new
                {
                    categoria_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    categoria_padre_id = table.Column<int>(type: "integer", nullable: true),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    slug = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    nivel = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)1),
                    activa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categorias", x => x.categoria_id);
                    table.ForeignKey(
                        name: "fk_categorias_categoria_padre_id",
                        column: x => x.categoria_padre_id,
                        principalTable: "categorias",
                        principalColumn: "categoria_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "marcas",
                columns: table => new
                {
                    marca_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    slug = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    logo_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    activa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marcas", x => x.marca_id);
                });

            migrationBuilder.CreateTable(
                name: "tiendas",
                columns: table => new
                {
                    tienda_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    empresa_id = table.Column<long>(type: "bigint", nullable: false),
                    sucursal_principal_id = table.Column<long>(type: "bigint", nullable: true),
                    nombre_tienda = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    slug = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: true),
                    logo_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    banner_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    moneda_defecto = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false, defaultValue: "USD"),
                    zona_horaria = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "UTC"),
                    politica_devoluciones = table.Column<string>(type: "text", nullable: true),
                    tiempo_preparacion_horas = table.Column<int>(type: "integer", nullable: false, defaultValue: 24),
                    calificacion_promedio = table.Column<decimal>(type: "numeric(3,2)", precision: 3, scale: 2, nullable: false, defaultValue: 0.00m),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "ACTIVA"),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tiendas", x => x.tienda_id);
                    table.CheckConstraint("ck_tiendas_calificacion_promedio", "calificacion_promedio >= 0 AND calificacion_promedio <= 5");
                    table.CheckConstraint("ck_tiendas_estado", "estado IN ('ACTIVA', 'PAUSADA', 'CERRADA')");
                    table.CheckConstraint("ck_tiendas_tiempo_preparacion_horas", "tiempo_preparacion_horas >= 0");
                    table.ForeignKey(
                        name: "fk_tiendas_empresa_id",
                        column: x => x.empresa_id,
                        principalTable: "empresas",
                        principalColumn: "empresa_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_tiendas_sucursal_principal_id",
                        column: x => x.sucursal_principal_id,
                        principalTable: "sucursales",
                        principalColumn: "sucursal_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "productos",
                columns: table => new
                {
                    producto_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tienda_id = table.Column<long>(type: "bigint", nullable: false),
                    marca_id = table.Column<int>(type: "integer", nullable: true),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "character varying(220)", maxLength: 220, nullable: false),
                    descripcion_corta = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    descripcion_larga = table.Column<string>(type: "text", nullable: true),
                    tipo_producto = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "FISICO"),
                    estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "BORRADOR"),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_productos", x => x.producto_id);
                    table.CheckConstraint("ck_productos_estado", "estado IN ('BORRADOR', 'PUBLICADO', 'ARCHIVADO')");
                    table.CheckConstraint("ck_productos_tipo_producto", "tipo_producto IN ('FISICO', 'DIGITAL', 'SERVICIO')");
                    table.ForeignKey(
                        name: "fk_productos_marca_id",
                        column: x => x.marca_id,
                        principalTable: "marcas",
                        principalColumn: "marca_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_productos_tienda_id",
                        column: x => x.tienda_id,
                        principalTable: "tiendas",
                        principalColumn: "tienda_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "productos_categorias",
                columns: table => new
                {
                    producto_id = table.Column<long>(type: "bigint", nullable: false),
                    categoria_id = table.Column<int>(type: "integer", nullable: false),
                    es_principal = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_productos_categorias", x => new { x.producto_id, x.categoria_id });
                    table.ForeignKey(
                        name: "fk_productos_categorias_categoria_id",
                        column: x => x.categoria_id,
                        principalTable: "categorias",
                        principalColumn: "categoria_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_productos_categorias_producto_id",
                        column: x => x.producto_id,
                        principalTable: "productos",
                        principalColumn: "producto_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "productos_variantes",
                columns: table => new
                {
                    variante_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_id = table.Column<long>(type: "bigint", nullable: false),
                    sku = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    codigo_barras = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    precio = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    precio_comparacion = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    peso_kg = table.Column<decimal>(type: "numeric(8,3)", precision: 8, scale: 3, nullable: true),
                    es_default = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    activa = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_productos_variantes", x => x.variante_id);
                    table.CheckConstraint("ck_productos_variantes_peso_kg", "peso_kg >= 0");
                    table.CheckConstraint("ck_productos_variantes_precio", "precio >= 0");
                    table.CheckConstraint("ck_productos_variantes_precio_comparacion", "precio_comparacion >= 0");
                    table.ForeignKey(
                        name: "fk_productos_variantes_producto_id",
                        column: x => x.producto_id,
                        principalTable: "productos",
                        principalColumn: "producto_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inventarios",
                columns: table => new
                {
                    inventario_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    almacen_id = table.Column<long>(type: "bigint", nullable: false),
                    variante_id = table.Column<long>(type: "bigint", nullable: false),
                    stock_disponible = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    stock_reservado = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    stock_minimo = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    actualizado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inventarios", x => x.inventario_id);
                    table.CheckConstraint("ck_inventarios_stock_disponible", "stock_disponible >= 0");
                    table.CheckConstraint("ck_inventarios_stock_minimo", "stock_minimo >= 0");
                    table.CheckConstraint("ck_inventarios_stock_reservado", "stock_reservado >= 0");
                    table.ForeignKey(
                        name: "fk_inventarios_almacen_id",
                        column: x => x.almacen_id,
                        principalTable: "almacenes",
                        principalColumn: "almacen_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_inventarios_variante_id",
                        column: x => x.variante_id,
                        principalTable: "productos_variantes",
                        principalColumn: "variante_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "productos_imagenes",
                columns: table => new
                {
                    imagen_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_id = table.Column<long>(type: "bigint", nullable: false),
                    variante_id = table.Column<long>(type: "bigint", nullable: true),
                    url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    texto_alternativo = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    orden = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    es_portada = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_productos_imagenes", x => x.imagen_id);
                    table.ForeignKey(
                        name: "fk_productos_imagenes_producto_id",
                        column: x => x.producto_id,
                        principalTable: "productos",
                        principalColumn: "producto_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_productos_imagenes_variante_id",
                        column: x => x.variante_id,
                        principalTable: "productos_variantes",
                        principalColumn: "variante_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "variantes_atributos",
                columns: table => new
                {
                    variante_id = table.Column<long>(type: "bigint", nullable: false),
                    atributo_id = table.Column<int>(type: "integer", nullable: false),
                    valor = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_variantes_atributos", x => new { x.variante_id, x.atributo_id });
                    table.ForeignKey(
                        name: "fk_variantes_atributos_atributo_id",
                        column: x => x.atributo_id,
                        principalTable: "atributos",
                        principalColumn: "atributo_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_variantes_atributos_variante_id",
                        column: x => x.variante_id,
                        principalTable: "productos_variantes",
                        principalColumn: "variante_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "movimientos_inventario",
                columns: table => new
                {
                    movimiento_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    inventario_id = table.Column<long>(type: "bigint", nullable: false),
                    usuario_id = table.Column<long>(type: "bigint", nullable: true),
                    tipo_movimiento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false),
                    stock_anterior = table.Column<int>(type: "integer", nullable: false),
                    stock_nuevo = table.Column<int>(type: "integer", nullable: false),
                    referencia_tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    referencia_id = table.Column<long>(type: "bigint", nullable: true),
                    motivo = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_movimientos_inventario", x => x.movimiento_id);
                    table.CheckConstraint("ck_movimientos_inventario_cantidad", "cantidad <> 0");
                    table.CheckConstraint("ck_movimientos_inventario_tipo_movimiento", "tipo_movimiento IN ('ENTRADA', 'SALIDA', 'RESERVA', 'LIBERACION', 'AJUSTE', 'DEVOLUCION')");
                    table.ForeignKey(
                        name: "fk_movimientos_inventario_inventario_id",
                        column: x => x.inventario_id,
                        principalTable: "inventarios",
                        principalColumn: "inventario_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_movimientos_inventario_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "usuario_id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_listas_deseos_variante_id",
                table: "listas_deseos",
                column: "variante_id");

            migrationBuilder.CreateIndex(
                name: "IX_envios_pedido_empresa_id",
                table: "envios",
                column: "pedido_empresa_id");

            migrationBuilder.CreateIndex(
                name: "IX_carritos_detalles_variante_id",
                table: "carritos_detalles",
                column: "variante_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_carritos_usuario_o_token",
                table: "carritos",
                sql: "usuario_id IS NOT NULL OR token_sesion IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "uq_atributos_nombre",
                table: "atributos",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_categorias_categoria_padre_id",
                table: "categorias",
                column: "categoria_padre_id");

            migrationBuilder.CreateIndex(
                name: "uq_categorias_slug",
                table: "categorias",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventarios_variante_id",
                table: "inventarios",
                column: "variante_id");

            migrationBuilder.CreateIndex(
                name: "uq_inventarios_almacen_id_variante_id",
                table: "inventarios",
                columns: new[] { "almacen_id", "variante_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_marcas_nombre",
                table: "marcas",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_marcas_slug",
                table: "marcas",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_movimientos_inventario_inventario_id",
                table: "movimientos_inventario",
                column: "inventario_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimientos_inventario_usuario_id",
                table: "movimientos_inventario",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_productos_marca_id",
                table: "productos",
                column: "marca_id");

            migrationBuilder.CreateIndex(
                name: "uq_productos_tienda_id_slug",
                table: "productos",
                columns: new[] { "tienda_id", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_productos_categorias_categoria_id",
                table: "productos_categorias",
                column: "categoria_id");

            migrationBuilder.CreateIndex(
                name: "IX_productos_imagenes_producto_id",
                table: "productos_imagenes",
                column: "producto_id");

            migrationBuilder.CreateIndex(
                name: "IX_productos_imagenes_variante_id",
                table: "productos_imagenes",
                column: "variante_id");

            migrationBuilder.CreateIndex(
                name: "uq_productos_variantes_producto_id_sku",
                table: "productos_variantes",
                columns: new[] { "producto_id", "sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tiendas_empresa_id",
                table: "tiendas",
                column: "empresa_id");

            migrationBuilder.CreateIndex(
                name: "IX_tiendas_sucursal_principal_id",
                table: "tiendas",
                column: "sucursal_principal_id");

            migrationBuilder.CreateIndex(
                name: "uq_tiendas_slug",
                table: "tiendas",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_variantes_atributos_atributo_id",
                table: "variantes_atributos",
                column: "atributo_id");

            migrationBuilder.AddForeignKey(
                name: "fk_carritos_detalles_variante_id",
                table: "carritos_detalles",
                column: "variante_id",
                principalTable: "productos_variantes",
                principalColumn: "variante_id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_documentos_empresas_revisado_por",
                table: "documentos_empresas",
                column: "revisado_por",
                principalTable: "usuarios",
                principalColumn: "usuario_id");

            migrationBuilder.AddForeignKey(
                name: "fk_envios_almacen_origen_id",
                table: "envios",
                column: "almacen_origen_id",
                principalTable: "almacenes",
                principalColumn: "almacen_id");

            migrationBuilder.AddForeignKey(
                name: "fk_envios_pedido_empresa_id",
                table: "envios",
                column: "pedido_empresa_id",
                principalTable: "pedidos_empresas",
                principalColumn: "pedido_empresa_id");

            migrationBuilder.AddForeignKey(
                name: "fk_listas_deseos_variante_id",
                table: "listas_deseos",
                column: "variante_id",
                principalTable: "productos_variantes",
                principalColumn: "variante_id");

            migrationBuilder.AddForeignKey(
                name: "fk_pedidos_detalles_almacen_id",
                table: "pedidos_detalles",
                column: "almacen_id",
                principalTable: "almacenes",
                principalColumn: "almacen_id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_pedidos_detalles_variante_id",
                table: "pedidos_detalles",
                column: "variante_id",
                principalTable: "productos_variantes",
                principalColumn: "variante_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_pedidos_empresas_tienda_id",
                table: "pedidos_empresas",
                column: "tienda_id",
                principalTable: "tiendas",
                principalColumn: "tienda_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_promociones_tienda_id",
                table: "promociones",
                column: "tienda_id",
                principalTable: "tiendas",
                principalColumn: "tienda_id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_carritos_detalles_variante_id",
                table: "carritos_detalles");

            migrationBuilder.DropForeignKey(
                name: "fk_documentos_empresas_revisado_por",
                table: "documentos_empresas");

            migrationBuilder.DropForeignKey(
                name: "fk_envios_almacen_origen_id",
                table: "envios");

            migrationBuilder.DropForeignKey(
                name: "fk_envios_pedido_empresa_id",
                table: "envios");

            migrationBuilder.DropForeignKey(
                name: "fk_listas_deseos_variante_id",
                table: "listas_deseos");

            migrationBuilder.DropForeignKey(
                name: "fk_pedidos_detalles_almacen_id",
                table: "pedidos_detalles");

            migrationBuilder.DropForeignKey(
                name: "fk_pedidos_detalles_variante_id",
                table: "pedidos_detalles");

            migrationBuilder.DropForeignKey(
                name: "fk_pedidos_empresas_tienda_id",
                table: "pedidos_empresas");

            migrationBuilder.DropForeignKey(
                name: "fk_promociones_tienda_id",
                table: "promociones");

            migrationBuilder.DropTable(
                name: "movimientos_inventario");

            migrationBuilder.DropTable(
                name: "productos_categorias");

            migrationBuilder.DropTable(
                name: "productos_imagenes");

            migrationBuilder.DropTable(
                name: "variantes_atributos");

            migrationBuilder.DropTable(
                name: "inventarios");

            migrationBuilder.DropTable(
                name: "categorias");

            migrationBuilder.DropTable(
                name: "atributos");

            migrationBuilder.DropTable(
                name: "productos_variantes");

            migrationBuilder.DropTable(
                name: "productos");

            migrationBuilder.DropTable(
                name: "marcas");

            migrationBuilder.DropTable(
                name: "tiendas");

            migrationBuilder.DropIndex(
                name: "IX_listas_deseos_variante_id",
                table: "listas_deseos");

            migrationBuilder.DropIndex(
                name: "IX_envios_pedido_empresa_id",
                table: "envios");

            migrationBuilder.DropIndex(
                name: "IX_carritos_detalles_variante_id",
                table: "carritos_detalles");

            migrationBuilder.DropCheckConstraint(
                name: "ck_carritos_usuario_o_token",
                table: "carritos");

            migrationBuilder.AlterColumn<string>(
                name: "token_sesion",
                table: "carritos",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(120)",
                oldMaxLength: 120,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "estado",
                table: "carritos",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldDefaultValue: "ACTIVO");

            migrationBuilder.AlterColumn<DateTime>(
                name: "actualizado_en",
                table: "carritos",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldDefaultValueSql: "CURRENT_TIMESTAMP");

            migrationBuilder.CreateTable(
                name: "auditoria",
                columns: table => new
                {
                    auditoria_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    accion = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    datos_anteriores = table.Column<string>(type: "jsonb", nullable: true),
                    datos_nuevos = table.Column<string>(type: "jsonb", nullable: true),
                    fecha_evento = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    ip_origen = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    registro_id = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    tabla_afectada = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    user_agent = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    usuario_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auditoria", x => x.auditoria_id);
                    table.CheckConstraint("CK_auditoria_accion", "accion IN ('INSERT', 'UPDATE', 'DELETE')");
                    table.ForeignKey(
                        name: "FK_auditoria_usuarios_usuario_id",
                        column: x => x.usuario_id,
                        principalTable: "usuarios",
                        principalColumn: "usuario_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_auditoria_usuario_id",
                table: "auditoria",
                column: "usuario_id");

            migrationBuilder.AddForeignKey(
                name: "fk_documentos_empresas_revisado_por",
                table: "documentos_empresas",
                column: "revisado_por",
                principalTable: "usuarios",
                principalColumn: "usuario_id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_envios_almacenes_almacen_origen_id",
                table: "envios",
                column: "almacen_origen_id",
                principalTable: "almacenes",
                principalColumn: "almacen_id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
