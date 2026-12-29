using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gestion360.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FinanzasYCaja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_MovimientoOrigenId",
                table: "MovimientoFinanciero");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_TransferenciaId",
                table: "MovimientoFinanciero");

            migrationBuilder.AddColumn<DateTime>(
                name: "AnuladaEn",
                table: "Transferencia",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_MovimientoOrigenId_Fecha",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "MovimientoOrigenId", "Fecha" },
                unique: true,
                filter: "[Origen] = 'Recurrente' AND [MovimientoOrigenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_MovimientoOrigenId_Origen",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "MovimientoOrigenId", "Origen" },
                unique: true,
                filter: "[Origen] = 'Anulacion' AND [MovimientoOrigenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_TransferenciaId_Tipo",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "TransferenciaId", "Tipo" },
                unique: true,
                filter: "[TransferenciaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Cuenta_UserId_Espacio_Estado",
                table: "Cuenta",
                columns: new[] { "UserId", "Espacio", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CierreCaja_UserId_CuentaId_Fecha",
                table: "CierreCaja",
                columns: new[] { "UserId", "CuentaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaFinanciera_UserId_Tipo_Nombre",
                table: "CategoriaFinanciera",
                columns: new[] { "UserId", "Tipo", "Nombre" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_MovimientoOrigenId_Fecha",
                table: "MovimientoFinanciero");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_MovimientoOrigenId_Origen",
                table: "MovimientoFinanciero");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_TransferenciaId_Tipo",
                table: "MovimientoFinanciero");

            migrationBuilder.DropIndex(
                name: "IX_Cuenta_UserId_Espacio_Estado",
                table: "Cuenta");

            migrationBuilder.DropIndex(
                name: "IX_CierreCaja_UserId_CuentaId_Fecha",
                table: "CierreCaja");

            migrationBuilder.DropIndex(
                name: "IX_CategoriaFinanciera_UserId_Tipo_Nombre",
                table: "CategoriaFinanciera");

            migrationBuilder.DropColumn(
                name: "AnuladaEn",
                table: "Transferencia");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_MovimientoOrigenId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "MovimientoOrigenId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_TransferenciaId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "TransferenciaId" });
        }
    }
}
