using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gestion360.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CreditoDevolucion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CreditoAplicado",
                table: "Devolucion",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Devolucion_Credito",
                table: "Devolucion",
                sql: "[CreditoAplicado] BETWEEN 0 AND [Monto]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Devolucion_Credito",
                table: "Devolucion");

            migrationBuilder.DropColumn(
                name: "CreditoAplicado",
                table: "Devolucion");
        }
    }
}
