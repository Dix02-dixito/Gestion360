using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gestion360.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AvisosProgramados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClaveAviso",
                table: "Notificacion",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notificacion_UserId_ClaveAviso",
                table: "Notificacion",
                columns: new[] { "UserId", "ClaveAviso" },
                unique: true,
                filter: "[ClaveAviso] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notificacion_UserId_ClaveAviso",
                table: "Notificacion");

            migrationBuilder.DropColumn(
                name: "ClaveAviso",
                table: "Notificacion");
        }
    }
}
