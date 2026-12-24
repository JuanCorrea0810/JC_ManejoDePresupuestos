using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManejoDePresupuestos.Migrations
{
    /// <inheritdoc />
    public partial class PresupuestosYBorrarTransaccion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Presupuestos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Año = table.Column<int>(type: "int", nullable: false),
                    MontoLimite = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Presupuestos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Presupuestos_AspNetUsers_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Presupuestos_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Presupuestos_CategoriaId",
                table: "Presupuestos",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Presupuestos_UsuarioId_CategoriaId_Año_Mes",
                table: "Presupuestos",
                columns: new[] { "UsuarioId", "CategoriaId", "Año", "Mes" },
                unique: true);

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE BorrarTransaccion
    @Id INT,
    @UsuarioId NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CuentaId INT;
    DECLARE @Monto DECIMAL(18,2);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @CuentaId = CuentaId, @Monto = Monto
        FROM Transacciones
        WHERE Id = @Id AND UsuarioId = @UsuarioId;

        IF @CuentaId IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50001, 'Transacción no encontrada para el usuario', 1;
        END

        -- Revierte el efecto de la transacción sobre el saldo de la cuenta
        UPDATE Cuentas
        SET Balance = Balance - @Monto
        WHERE Id = @CuentaId AND UsuarioId = @UsuarioId;

        DELETE FROM Transacciones
        WHERE Id = @Id AND UsuarioId = @UsuarioId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS BorrarTransaccion;");

            migrationBuilder.DropTable(
                name: "Presupuestos");
        }
    }
}
