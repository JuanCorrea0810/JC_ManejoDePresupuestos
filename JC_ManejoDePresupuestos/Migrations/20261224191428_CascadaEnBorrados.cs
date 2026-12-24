using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManejoDePresupuestos.Migrations
{
    /// <inheritdoc />
    public partial class CascadaEnBorrados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // La migración inicial creó estas FK con NO ACTION, aunque el modelo y el
            // snapshot siempre declararon Cascade. Se alinea la BD con el modelo.
            migrationBuilder.DropForeignKey(
                name: "FK_Transacciones_Cuentas_CuentaId",
                table: "Transacciones");

            migrationBuilder.AddForeignKey(
                name: "FK_Transacciones_Cuentas_CuentaId",
                table: "Transacciones",
                column: "CuentaId",
                principalTable: "Cuentas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.DropForeignKey(
                name: "FK_Transacciones_Categorias_CategoriaId",
                table: "Transacciones");

            migrationBuilder.AddForeignKey(
                name: "FK_Transacciones_Categorias_CategoriaId",
                table: "Transacciones",
                column: "CategoriaId",
                principalTable: "Categorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.DropForeignKey(
                name: "FK_Cuentas_TipoCuentas_TipoCuentasId",
                table: "Cuentas");

            migrationBuilder.AddForeignKey(
                name: "FK_Cuentas_TipoCuentas_TipoCuentasId",
                table: "Cuentas",
                column: "TipoCuentasId",
                principalTable: "TipoCuentas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Transacciones_Cuentas_CuentaId",
                table: "Transacciones");

            migrationBuilder.AddForeignKey(
                name: "FK_Transacciones_Cuentas_CuentaId",
                table: "Transacciones",
                column: "CuentaId",
                principalTable: "Cuentas",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.DropForeignKey(
                name: "FK_Transacciones_Categorias_CategoriaId",
                table: "Transacciones");

            migrationBuilder.AddForeignKey(
                name: "FK_Transacciones_Categorias_CategoriaId",
                table: "Transacciones",
                column: "CategoriaId",
                principalTable: "Categorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);

            migrationBuilder.DropForeignKey(
                name: "FK_Cuentas_TipoCuentas_TipoCuentasId",
                table: "Cuentas");

            migrationBuilder.AddForeignKey(
                name: "FK_Cuentas_TipoCuentas_TipoCuentasId",
                table: "Cuentas",
                column: "TipoCuentasId",
                principalTable: "TipoCuentas",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }
    }
}
