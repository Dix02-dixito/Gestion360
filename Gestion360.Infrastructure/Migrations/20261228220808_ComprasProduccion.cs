using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gestion360.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ComprasProduccion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CostoMateriales",
                table: "LoteProduccion",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CostosIndirectos",
                table: "LoteProduccion",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ManoObra",
                table: "LoteProduccion",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreProducto",
                table: "LoteProduccion",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreReceta",
                table: "LoteProduccion",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProductoId",
                table: "LoteProduccion",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreArticulo",
                table: "CompraDetalle",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreProveedor",
                table: "Compra",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.DropCheckConstraint("CK_AjusteInventario_Cantidad", "AjusteInventario");
            migrationBuilder.DropForeignKey("FK_AjusteInventario_Producto_UserId_ProductoId", "AjusteInventario");
            migrationBuilder.DropIndex("IX_AjusteInventario_UserId_ProductoId", "AjusteInventario");
            migrationBuilder.AlterColumn<Guid>(
                name: "ProductoId",
                table: "AjusteInventario",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<decimal>(
                name: "Cantidad",
                table: "AjusteInventario",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddCheckConstraint("CK_AjusteInventario_Cantidad", "AjusteInventario", "[Cantidad] > 0");
            migrationBuilder.CreateIndex("IX_AjusteInventario_UserId_ProductoId", "AjusteInventario", new[] { "UserId", "ProductoId" });
            migrationBuilder.AddForeignKey("FK_AjusteInventario_Producto_UserId_ProductoId", "AjusteInventario",
                new[] { "UserId", "ProductoId" }, "Producto", principalColumns: new[] { "UserId", "Id" });


            migrationBuilder.AddColumn<Guid>(
                name: "MateriaPrimaId",
                table: "AjusteInventario",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoteProduccion_UserId_ProductoId",
                table: "LoteProduccion",
                columns: new[] { "UserId", "ProductoId" });

            migrationBuilder.CreateIndex(
                name: "IX_LoteProduccion_UserId_Situacion_Fecha",
                table: "LoteProduccion",
                columns: new[] { "UserId", "Situacion", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Compra_UserId_Situacion_Fecha",
                table: "Compra",
                columns: new[] { "UserId", "Situacion", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_AjusteInventario_UserId_MateriaPrimaId",
                table: "AjusteInventario",
                columns: new[] { "UserId", "MateriaPrimaId" });

            // SQL dinámico para que el script idempotente pueda compilar antes de crear estas columnas.
            migrationBuilder.Sql("""
                EXEC(N'UPDATE c SET NombreProveedor = p.RazonSocial FROM Compra c
                    JOIN Proveedor p ON p.Id = c.ProveedorId AND p.UserId = c.UserId;
                    UPDATE d SET NombreArticulo = COALESCE(p.Nombre, m.Nombre) FROM CompraDetalle d
                    LEFT JOIN Producto p ON p.Id = d.ProductoId AND p.UserId = d.UserId
                    LEFT JOIN MateriaPrima m ON m.Id = d.MateriaPrimaId AND m.UserId = d.UserId;
                    UPDATE l SET ProductoId = r.ProductoId, NombreReceta = r.Nombre, NombreProducto = p.Nombre
                    FROM LoteProduccion l JOIN Receta r ON r.Id = l.RecetaId AND r.UserId = l.UserId
                    JOIN Producto p ON p.Id = r.ProductoId AND p.UserId = r.UserId;')
                """);

            migrationBuilder.AddCheckConstraint(
                name: "CK_AjusteInventario_Articulo",
                table: "AjusteInventario",
                sql: "([ProductoId] IS NOT NULL AND [MateriaPrimaId] IS NULL) OR\n([ProductoId] IS NULL AND [MateriaPrimaId] IS NOT NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_AjusteInventario_MateriaPrima_UserId_MateriaPrimaId",
                table: "AjusteInventario",
                columns: new[] { "UserId", "MateriaPrimaId" },
                principalTable: "MateriaPrima",
                principalColumns: new[] { "UserId", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_LoteProduccion_Producto_UserId_ProductoId",
                table: "LoteProduccion",
                columns: new[] { "UserId", "ProductoId" },
                principalTable: "Producto",
                principalColumns: new[] { "UserId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM AjusteInventario WHERE ProductoId IS NULL OR Cantidad > 2147483647 OR Cantidad <> FLOOR(Cantidad))
                    THROW 51000, 'Existen ajustes incompatibles con la versión anterior.', 1;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_AjusteInventario_MateriaPrima_UserId_MateriaPrimaId",
                table: "AjusteInventario");

            migrationBuilder.DropForeignKey(
                name: "FK_LoteProduccion_Producto_UserId_ProductoId",
                table: "LoteProduccion");

            migrationBuilder.DropIndex(
                name: "IX_LoteProduccion_UserId_ProductoId",
                table: "LoteProduccion");

            migrationBuilder.DropIndex(
                name: "IX_LoteProduccion_UserId_Situacion_Fecha",
                table: "LoteProduccion");

            migrationBuilder.DropIndex(
                name: "IX_Compra_UserId_Situacion_Fecha",
                table: "Compra");

            migrationBuilder.DropIndex(
                name: "IX_AjusteInventario_UserId_MateriaPrimaId",
                table: "AjusteInventario");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AjusteInventario_Articulo",
                table: "AjusteInventario");

            migrationBuilder.DropColumn(
                name: "CostoMateriales",
                table: "LoteProduccion");

            migrationBuilder.DropColumn(
                name: "CostosIndirectos",
                table: "LoteProduccion");

            migrationBuilder.DropColumn(
                name: "ManoObra",
                table: "LoteProduccion");

            migrationBuilder.DropColumn(
                name: "NombreProducto",
                table: "LoteProduccion");

            migrationBuilder.DropColumn(
                name: "NombreReceta",
                table: "LoteProduccion");

            migrationBuilder.DropColumn(
                name: "ProductoId",
                table: "LoteProduccion");

            migrationBuilder.DropColumn(
                name: "NombreArticulo",
                table: "CompraDetalle");

            migrationBuilder.DropColumn(
                name: "NombreProveedor",
                table: "Compra");

            migrationBuilder.DropColumn(
                name: "MateriaPrimaId",
                table: "AjusteInventario");

            migrationBuilder.DropCheckConstraint("CK_AjusteInventario_Cantidad", "AjusteInventario");
            migrationBuilder.DropForeignKey("FK_AjusteInventario_Producto_UserId_ProductoId", "AjusteInventario");
            migrationBuilder.DropIndex("IX_AjusteInventario_UserId_ProductoId", "AjusteInventario");
            migrationBuilder.AlterColumn<Guid>(
                name: "ProductoId",
                table: "AjusteInventario",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Cantidad",
                table: "AjusteInventario",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddCheckConstraint("CK_AjusteInventario_Cantidad", "AjusteInventario", "[Cantidad] > 0");
            migrationBuilder.CreateIndex("IX_AjusteInventario_UserId_ProductoId", "AjusteInventario", new[] { "UserId", "ProductoId" });
            migrationBuilder.AddForeignKey("FK_AjusteInventario_Producto_UserId_ProductoId", "AjusteInventario",
                new[] { "UserId", "ProductoId" }, "Producto", principalColumns: new[] { "UserId", "Id" });

        }
    }
}
