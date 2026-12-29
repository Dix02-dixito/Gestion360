using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gestion360.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FinanzasPersonales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_GastoPersonalId",
                table: "MovimientoFinanciero");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_IngresoPersonalId",
                table: "MovimientoFinanciero");

            migrationBuilder.DropIndex(
                name: "IX_GastoPersonal_UserId_CategoriaPersonalId",
                table: "GastoPersonal");

            migrationBuilder.AddColumn<Guid>(
                name: "OrigenId",
                table: "IngresoPersonal",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OrigenId",
                table: "GastoPersonal",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_GastoPersonalId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "GastoPersonalId" },
                unique: true,
                filter: "[GastoPersonalId] IS NOT NULL AND [AnuladoEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_IngresoPersonalId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "IngresoPersonalId" },
                unique: true,
                filter: "[IngresoPersonalId] IS NOT NULL AND [AnuladoEn] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_IngresoPersonal_UserId_CuentaId_Fecha",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "CuentaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_IngresoPersonal_UserId_OrigenId_Fecha",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "OrigenId", "Fecha" },
                unique: true,
                filter: "[OrigenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GastoPersonal_UserId_CategoriaPersonalId_Fecha",
                table: "GastoPersonal",
                columns: new[] { "UserId", "CategoriaPersonalId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoPersonal_UserId_OrigenId_Fecha",
                table: "GastoPersonal",
                columns: new[] { "UserId", "OrigenId", "Fecha" },
                unique: true,
                filter: "[OrigenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaPersonal_UserId_Tipo_Nombre",
                table: "CategoriaPersonal",
                columns: new[] { "UserId", "Tipo", "Nombre" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_GastoPersonal_GastoPersonal_UserId_OrigenId",
                table: "GastoPersonal",
                columns: new[] { "UserId", "OrigenId" },
                principalTable: "GastoPersonal",
                principalColumns: new[] { "UserId", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_IngresoPersonal_IngresoPersonal_UserId_OrigenId",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "OrigenId" },
                principalTable: "IngresoPersonal",
                principalColumns: new[] { "UserId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GastoPersonal_GastoPersonal_UserId_OrigenId",
                table: "GastoPersonal");

            migrationBuilder.DropForeignKey(
                name: "FK_IngresoPersonal_IngresoPersonal_UserId_OrigenId",
                table: "IngresoPersonal");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_GastoPersonalId",
                table: "MovimientoFinanciero");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoFinanciero_UserId_IngresoPersonalId",
                table: "MovimientoFinanciero");

            migrationBuilder.DropIndex(
                name: "IX_IngresoPersonal_UserId_CuentaId_Fecha",
                table: "IngresoPersonal");

            migrationBuilder.DropIndex(
                name: "IX_IngresoPersonal_UserId_OrigenId_Fecha",
                table: "IngresoPersonal");

            migrationBuilder.DropIndex(
                name: "IX_GastoPersonal_UserId_CategoriaPersonalId_Fecha",
                table: "GastoPersonal");

            migrationBuilder.DropIndex(
                name: "IX_GastoPersonal_UserId_OrigenId_Fecha",
                table: "GastoPersonal");

            migrationBuilder.DropIndex(
                name: "IX_CategoriaPersonal_UserId_Tipo_Nombre",
                table: "CategoriaPersonal");

            migrationBuilder.DropColumn(
                name: "OrigenId",
                table: "IngresoPersonal");

            migrationBuilder.DropColumn(
                name: "OrigenId",
                table: "GastoPersonal");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_GastoPersonalId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "GastoPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_IngresoPersonalId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "IngresoPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoPersonal_UserId_CategoriaPersonalId",
                table: "GastoPersonal",
                columns: new[] { "UserId", "CategoriaPersonalId" });
        }
    }
}
