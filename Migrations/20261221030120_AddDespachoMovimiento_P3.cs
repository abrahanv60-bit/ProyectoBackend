using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddDespachoMovimiento_P3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_movimientos_inventario_tipo_movimiento",
                table: "movimientos_inventario");

            migrationBuilder.AddCheckConstraint(
                name: "ck_movimientos_inventario_tipo_movimiento",
                table: "movimientos_inventario",
                sql: "tipo_movimiento IN ('ENTRADA', 'SALIDA', 'RESERVA', 'LIBERACION', 'DESPACHO', 'AJUSTE', 'DEVOLUCION')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_movimientos_inventario_tipo_movimiento",
                table: "movimientos_inventario");

            migrationBuilder.AddCheckConstraint(
                name: "ck_movimientos_inventario_tipo_movimiento",
                table: "movimientos_inventario",
                sql: "tipo_movimiento IN ('ENTRADA', 'SALIDA', 'RESERVA', 'LIBERACION', 'AJUSTE', 'DEVOLUCION')");
        }
    }
}
