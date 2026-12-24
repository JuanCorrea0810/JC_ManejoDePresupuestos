using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManejoDePresupuestos.Migrations
{
    /// <inheritdoc />
    public partial class InicializarObjetosYSemillas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[] { "User", "8f3b2c1e-5a44-4d2b-9c77-2a1e6f0d9b31", "User", "USER" });

            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM dbo.TiposOperaciones WHERE Id = 1)
BEGIN
    SET IDENTITY_INSERT dbo.TiposOperaciones ON;
    INSERT INTO dbo.TiposOperaciones (Id, Nombre) VALUES (1, N'Ingreso'), (2, N'Gasto');
    SET IDENTITY_INSERT dbo.TiposOperaciones OFF;
END");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE CrearTransaccion
    @UsuarioId NVARCHAR(450),
    @FechaTransaccion DATETIME2,
    @Monto DECIMAL(18,2),
    @CategoriaId INT,
    @CuentaId INT,
    @Nota NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TipoOperacionId INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @TipoOperacionId = TipoOperacionId
        FROM Categorias
        WHERE Id = @CategoriaId AND UsuarioId = @UsuarioId;

        IF @TipoOperacionId IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50002, 'Categoría no válida para el usuario', 1;
        END

        IF NOT EXISTS (SELECT 1 FROM Cuentas WHERE Id = @CuentaId AND UsuarioId = @UsuarioId)
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50003, 'Cuenta no válida para el usuario', 1;
        END

        INSERT INTO Transacciones (UsuarioId, FechaTransaccion, Monto, Nota, TipoOperacionId, CuentaId, CategoriaId)
        VALUES (@UsuarioId, @FechaTransaccion, @Monto, @Nota, @TipoOperacionId, @CuentaId, @CategoriaId);

        UPDATE Cuentas
        SET Balance = Balance + @Monto
        WHERE Id = @CuentaId AND UsuarioId = @UsuarioId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE ActualizarTransaccion
    @Id INT,
    @UsuarioId NVARCHAR(450),
    @FechaTransaccion DATETIME2,
    @Monto DECIMAL(18,2),
    @MontoAnterior DECIMAL(18,2),
    @CuentaId INT,
    @CuentaAnteriorId INT,
    @CategoriaId INT,
    @Nota NVARCHAR(450)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @TipoOperacionId INT;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM Transacciones WHERE Id = @Id AND UsuarioId = @UsuarioId)
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50004, 'Transacción no válida para el usuario', 1;
        END

        SELECT @TipoOperacionId = TipoOperacionId
        FROM Categorias
        WHERE Id = @CategoriaId AND UsuarioId = @UsuarioId;

        IF @TipoOperacionId IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50002, 'Categoría no válida para el usuario', 1;
        END

        IF NOT EXISTS (SELECT 1 FROM Cuentas WHERE Id = @CuentaId AND UsuarioId = @UsuarioId)
        BEGIN
            ROLLBACK TRANSACTION;
            THROW 50003, 'Cuenta no válida para el usuario', 1;
        END

        UPDATE Cuentas
        SET Balance = Balance - @MontoAnterior
        WHERE Id = @CuentaAnteriorId AND UsuarioId = @UsuarioId;

        UPDATE Cuentas
        SET Balance = Balance + @Monto
        WHERE Id = @CuentaId AND UsuarioId = @UsuarioId;

        UPDATE Transacciones
        SET FechaTransaccion = @FechaTransaccion,
            Monto = @Monto,
            Nota = @Nota,
            CuentaId = @CuentaId,
            CategoriaId = @CategoriaId,
            TipoOperacionId = @TipoOperacionId
        WHERE Id = @Id AND UsuarioId = @UsuarioId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE ReporteSemanal
    @UsuarioId NVARCHAR(450),
    @FechaInicio DATETIME2,
    @FechaFin DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ((DAY(t.FechaTransaccion) - 1) / 7) + 1 AS Semana,
           SUM(ABS(t.Monto)) AS Monto,
           c.TipoOperacionId AS TipoOperacionId
    FROM Transacciones t
    INNER JOIN Categorias c ON c.Id = t.CategoriaId
    WHERE t.UsuarioId = @UsuarioId
      AND t.FechaTransaccion >= @FechaInicio
      AND t.FechaTransaccion < DATEADD(DAY, 1, @FechaFin)
    GROUP BY ((DAY(t.FechaTransaccion) - 1) / 7) + 1, c.TipoOperacionId
    ORDER BY Semana;
END");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE ReporteMensual
    @UsuarioId NVARCHAR(450),
    @Year INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT MONTH(t.FechaTransaccion) AS Mes,
           SUM(ABS(t.Monto)) AS Monto,
           c.TipoOperacionId AS TipoOperacionId
    FROM Transacciones t
    INNER JOIN Categorias c ON c.Id = t.CategoriaId
    WHERE t.UsuarioId = @UsuarioId
      AND YEAR(t.FechaTransaccion) = @Year
    GROUP BY MONTH(t.FechaTransaccion), c.TipoOperacionId
    ORDER BY Mes;
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS CrearTransaccion;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS ActualizarTransaccion;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS ReporteSemanal;");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS ReporteMensual;");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "User");

            migrationBuilder.Sql("DELETE FROM dbo.TiposOperaciones WHERE Id IN (1, 2);");
        }
    }
}
