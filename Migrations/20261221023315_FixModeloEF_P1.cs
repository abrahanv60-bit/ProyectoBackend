using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class FixModeloEF_P1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_documentos_empresas_revisado_por",
                table: "documentos_empresas");

            migrationBuilder.DropForeignKey(
                name: "fk_envios_almacen_origen_id",
                table: "envios");

            migrationBuilder.DropIndex(
                name: "IX_carritos_usuario_id",
                table: "carritos");

            migrationBuilder.CreateIndex(
                name: "uq_carritos_usuario_activo",
                table: "carritos",
                column: "usuario_id",
                unique: true,
                filter: "estado = 'ACTIVO' AND usuario_id IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "fk_documentos_empresas_revisado_por",
                table: "documentos_empresas",
                column: "revisado_por",
                principalTable: "usuarios",
                principalColumn: "usuario_id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_envios_almacen_origen_id",
                table: "envios",
                column: "almacen_origen_id",
                principalTable: "almacenes",
                principalColumn: "almacen_id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_documentos_empresas_revisado_por",
                table: "documentos_empresas");

            migrationBuilder.DropForeignKey(
                name: "fk_envios_almacen_origen_id",
                table: "envios");

            migrationBuilder.DropIndex(
                name: "uq_carritos_usuario_activo",
                table: "carritos");

            migrationBuilder.CreateIndex(
                name: "IX_carritos_usuario_id",
                table: "carritos",
                column: "usuario_id");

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
        }
    }
}
