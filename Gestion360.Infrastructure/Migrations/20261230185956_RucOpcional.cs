using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gestion360.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RucOpcional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proveedor_UserId_Ruc",
                table: "Proveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Proveedor_Ruc",
                table: "Proveedor");

            migrationBuilder.AlterColumn<string>(
                name: "Ruc",
                table: "Proveedor",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(11)",
                oldMaxLength: 11);

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_UserId_Ruc",
                table: "Proveedor",
                columns: new[] { "UserId", "Ruc" },
                unique: true,
                filter: "[Ruc] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Proveedor_Ruc",
                table: "Proveedor",
                sql: "[Ruc] IS NULL OR (LEN([Ruc]) = 11 AND [Ruc] NOT LIKE '%[^0-9]%')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [Proveedor] WHERE [Ruc] IS NULL)
                    THROW 50010, N'Para revertir la migración, completa el RUC de todos los proveedores, incluidos los archivados.', 1;
                """);

            migrationBuilder.DropIndex(
                name: "IX_Proveedor_UserId_Ruc",
                table: "Proveedor");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Proveedor_Ruc",
                table: "Proveedor");

            migrationBuilder.AlterColumn<string>(
                name: "Ruc",
                table: "Proveedor",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(11)",
                oldMaxLength: 11,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_UserId_Ruc",
                table: "Proveedor",
                columns: new[] { "UserId", "Ruc" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Proveedor_Ruc",
                table: "Proveedor",
                sql: "LEN([Ruc]) = 11 AND [Ruc] NOT LIKE '%[^0-9]%'");
        }
    }
}
