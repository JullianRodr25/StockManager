using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCantidadesDecimales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQL Server no deja cambiar el tipo de una columna mientras un CHECK depende de ella: se
            // sueltan antes del cambio (con guarda por si ya no existen) y se vuelven a crear al final.
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Producto_StockActual_GreaterOrEqual_Zero') ALTER TABLE [Productos] DROP CONSTRAINT [CK_Producto_StockActual_GreaterOrEqual_Zero];");
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_MovimientoStock_Cantidad_NotZero') ALTER TABLE [MovimientosStock] DROP CONSTRAINT [CK_MovimientoStock_Cantidad_NotZero];");
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_DetalleDevolucion_Cantidad_Positiva') ALTER TABLE [DetallesDevolucion] DROP CONSTRAINT [CK_DetalleDevolucion_Cantidad_Positiva];");

            migrationBuilder.AlterColumn<decimal>(
                name: "StockActual",
                table: "Productos",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<decimal>(
                name: "Cantidad",
                table: "MovimientosStock",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<decimal>(
                name: "Cantidad",
                table: "DetallesVenta",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<decimal>(
                name: "Cantidad",
                table: "DetallesPedido",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<decimal>(
                name: "Cantidad",
                table: "DetallesDevolucion",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<decimal>(
                name: "Cantidad",
                table: "DetallesCotizacion",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<decimal>(
                name: "CantidadDeseada",
                table: "BackorderRequests",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Producto_StockActual_GreaterOrEqual_Zero",
                table: "Productos",
                sql: "[StockActual] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MovimientoStock_Cantidad_NotZero",
                table: "MovimientosStock",
                sql: "[Cantidad] <> 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DetalleDevolucion_Cantidad_Positiva",
                table: "DetallesDevolucion",
                sql: "[Cantidad] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // SQL Server no deja cambiar el tipo de una columna mientras un CHECK depende de ella: se
            // sueltan antes del cambio (con guarda por si ya no existen) y se vuelven a crear al final.
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Producto_StockActual_GreaterOrEqual_Zero') ALTER TABLE [Productos] DROP CONSTRAINT [CK_Producto_StockActual_GreaterOrEqual_Zero];");
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_MovimientoStock_Cantidad_NotZero') ALTER TABLE [MovimientosStock] DROP CONSTRAINT [CK_MovimientoStock_Cantidad_NotZero];");
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_DetalleDevolucion_Cantidad_Positiva') ALTER TABLE [DetallesDevolucion] DROP CONSTRAINT [CK_DetalleDevolucion_Cantidad_Positiva];");

            migrationBuilder.AlterColumn<int>(
                name: "StockActual",
                table: "Productos",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AlterColumn<int>(
                name: "Cantidad",
                table: "MovimientosStock",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AlterColumn<int>(
                name: "Cantidad",
                table: "DetallesVenta",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AlterColumn<int>(
                name: "Cantidad",
                table: "DetallesPedido",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AlterColumn<int>(
                name: "Cantidad",
                table: "DetallesDevolucion",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AlterColumn<int>(
                name: "Cantidad",
                table: "DetallesCotizacion",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AlterColumn<int>(
                name: "CantidadDeseada",
                table: "BackorderRequests",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Producto_StockActual_GreaterOrEqual_Zero",
                table: "Productos",
                sql: "[StockActual] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MovimientoStock_Cantidad_NotZero",
                table: "MovimientosStock",
                sql: "[Cantidad] <> 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DetalleDevolucion_Cantidad_Positiva",
                table: "DetallesDevolucion",
                sql: "[Cantidad] > 0");
        }
    }
}
