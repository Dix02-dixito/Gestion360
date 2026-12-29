using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gestion360.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DocumentosComerciales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NombreProducto",
                table: "VentaDetalle",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreCliente",
                table: "Venta",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PreciosConIgv",
                table: "Venta",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PreciosConIgv",
                table: "Pedido",
                type: "bit",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NombreProducto",
                table: "VentaDetalle");

            migrationBuilder.DropColumn(
                name: "NombreCliente",
                table: "Venta");

            migrationBuilder.DropColumn(
                name: "PreciosConIgv",
                table: "Venta");

            migrationBuilder.DropColumn(
                name: "PreciosConIgv",
                table: "Pedido");
        }
    }
}
