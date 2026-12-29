using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gestion360.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AjusteInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Aumentar = table.Column<bool>(type: "bit", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AjusteInventario", x => x.Id);
                    table.UniqueConstraint("AK_AjusteInventario_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_AjusteInventario_Cantidad", "[Cantidad] > 0");
                });

            migrationBuilder.CreateTable(
                name: "Archivo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    NombreOriginal = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Clave = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Bytes = table.Column<long>(type: "bigint", nullable: false),
                    Ancho = table.Column<int>(type: "int", nullable: true),
                    Alto = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Archivo", x => x.Id);
                    table.UniqueConstraint("AK_Archivo_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Archivo_Tamano", "[Bytes] > 0");
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    IntentosFallidos = table.Column<int>(type: "int", nullable: false),
                    BloqueadoHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AvatarId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Usuario_Archivo_Id_AvatarId",
                        columns: x => new { x.Id, x.AvatarId },
                        principalTable: "Archivo",
                        principalColumns: new[] { "UserId", "Id" });
                });

            migrationBuilder.CreateTable(
                name: "Categoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Color = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categoria", x => x.Id);
                    table.UniqueConstraint("AK_Categoria_UserId_Id", x => new { x.UserId, x.Id });
                    table.ForeignKey(
                        name: "FK_Categoria_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CategoriaFinanciera",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriaFinanciera", x => x.Id);
                    table.UniqueConstraint("AK_CategoriaFinanciera_UserId_Id", x => new { x.UserId, x.Id });
                    table.ForeignKey(
                        name: "FK_CategoriaFinanciera_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CategoriaPersonal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Icono = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriaPersonal", x => x.Id);
                    table.UniqueConstraint("AK_CategoriaPersonal_UserId_Id", x => new { x.UserId, x.Id });
                    table.ForeignKey(
                        name: "FK_CategoriaPersonal_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Cliente",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Correo = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Distrito = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cliente", x => x.Id);
                    table.UniqueConstraint("AK_Cliente_UserId_Id", x => new { x.UserId, x.Id });
                    table.ForeignKey(
                        name: "FK_Cliente_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CodigoRecuperacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoHash = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    ExpiraEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VerificadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CodigoRecuperacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CodigoRecuperacion_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Cuenta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Banco = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    SaldoInicial = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Saldo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cuenta", x => x.Id);
                    table.UniqueConstraint("AK_Cuenta_UserId_Espacio_Id", x => new { x.UserId, x.Espacio, x.Id });
                    table.UniqueConstraint("AK_Cuenta_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Cuenta_Archivo", "[Estado] <> 'Archivado' OR [Saldo] = 0");
                    table.CheckConstraint("CK_Cuenta_Saldo", "[Saldo] >= 0 AND [SaldoInicial] >= 0");
                    table.ForeignKey(
                        name: "FK_Cuenta_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MetaAhorro",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    HorizonteMeses = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AhorroMensualObjetivo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetaAhorro", x => x.Id);
                    table.CheckConstraint("CK_MetaAhorro_Objetivo", "[Monto] > 0 AND [HorizonteMeses] > 0 AND [AhorroMensualObjetivo] >= 0");
                    table.ForeignKey(
                        name: "FK_MetaAhorro_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Negocio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Ruc = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    Rubro = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Correo = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    StockMinimoPorDefecto = table.Column<int>(type: "int", nullable: false),
                    PreciosConIgv = table.Column<bool>(type: "bit", nullable: false),
                    Alertas = table.Column<bool>(type: "bit", nullable: false),
                    VentasAlCredito = table.Column<bool>(type: "bit", nullable: false),
                    LogoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PasoCompletado = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Negocio", x => x.Id);
                    table.CheckConstraint("CK_Negocio_Configuracion", "[StockMinimoPorDefecto] >= 0 AND [PasoCompletado] BETWEEN 0 AND 3 AND [Moneda] = 'PEN'");
                    table.CheckConstraint("CK_Negocio_Ruc", "[Ruc] IS NULL OR (LEN([Ruc]) = 11 AND [Ruc] NOT LIKE '%[^0-9]%')");
                    table.ForeignKey(
                        name: "FK_Negocio_Archivo_UserId_LogoId",
                        columns: x => new { x.UserId, x.LogoId },
                        principalTable: "Archivo",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Negocio_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Notificacion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: false),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Ruta = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    LeidaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notificacion_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Preferencias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EspacioInicial = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Idioma = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    ZonaHoraria = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Notificaciones = table.Column<bool>(type: "bit", nullable: false),
                    Stock = table.Column<bool>(type: "bit", nullable: false),
                    Pedidos = table.Column<bool>(type: "bit", nullable: false),
                    Vencimientos = table.Column<bool>(type: "bit", nullable: false),
                    Presupuestos = table.Column<bool>(type: "bit", nullable: false),
                    Pagos = table.Column<bool>(type: "bit", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Preferencias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Preferencias_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Proveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RazonSocial = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Ruc = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    Rubro = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Contacto = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proveedor", x => x.Id);
                    table.UniqueConstraint("AK_Proveedor_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Proveedor_Ruc", "LEN([Ruc]) = 11 AND [Ruc] NOT LIKE '%[^0-9]%'");
                    table.ForeignKey(
                        name: "FK_Proveedor_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Recordatorio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Detalle = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Frecuencia = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Completado = table.Column<bool>(type: "bit", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Recordatorio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Recordatorio_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RefreshToken",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    FamiliaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpiraEn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevocadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReemplazadoPorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshToken", x => x.Id);
                    table.UniqueConstraint("AK_RefreshToken_UserId_Id", x => new { x.UserId, x.Id });
                    table.ForeignKey(
                        name: "FK_RefreshToken_RefreshToken_UserId_ReemplazadoPorId",
                        columns: x => new { x.UserId, x.ReemplazadoPorId },
                        principalTable: "RefreshToken",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_RefreshToken_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GastoHormiga",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    VecesAlMes = table.Column<int>(type: "int", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    CategoriaPersonalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GastoHormiga", x => x.Id);
                    table.CheckConstraint("CK_GastoHormiga_Periodo", "[Mes] BETWEEN 1 AND 12 AND [Anio] BETWEEN 1 AND 9999 AND [CostoUnitario] > 0 AND [VecesAlMes] > 0");
                    table.ForeignKey(
                        name: "FK_GastoHormiga_CategoriaPersonal_UserId_CategoriaPersonalId",
                        columns: x => new { x.UserId, x.CategoriaPersonalId },
                        principalTable: "CategoriaPersonal",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_GastoHormiga_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Presupuesto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoriaPersonalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Presupuesto", x => x.Id);
                    table.CheckConstraint("CK_Presupuesto_Periodo", "[Mes] BETWEEN 1 AND 12 AND [Anio] BETWEEN 1 AND 9999 AND [Monto] >= 0");
                    table.ForeignKey(
                        name: "FK_Presupuesto_CategoriaPersonal_UserId_CategoriaPersonalId",
                        columns: x => new { x.UserId, x.CategoriaPersonalId },
                        principalTable: "CategoriaPersonal",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Presupuesto_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Pedido",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    ClienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Canal = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaEntrega = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Anticipo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendiente = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Notas = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Situacion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pedido", x => x.Id);
                    table.UniqueConstraint("AK_Pedido_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Pedido_Montos", "[Total] > 0 AND [Anticipo] BETWEEN 0 AND [Total] AND [SaldoPendiente] BETWEEN 0 AND [Total]");
                    table.ForeignKey(
                        name: "FK_Pedido_Cliente_UserId_ClienteId",
                        columns: x => new { x.UserId, x.ClienteId },
                        principalTable: "Cliente",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Pedido_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CierreCaja",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Esperado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Contado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CierreCaja", x => x.Id);
                    table.CheckConstraint("CK_CierreCaja_Contado", "[Contado] >= 0");
                    table.CheckConstraint("CK_CierreCaja_Espacio", "[Espacio] = 'Negocio'");
                    table.ForeignKey(
                        name: "FK_CierreCaja_Cuenta_UserId_Espacio_CuentaId",
                        columns: x => new { x.UserId, x.Espacio, x.CuentaId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Espacio", "Id" });
                    table.ForeignKey(
                        name: "FK_CierreCaja_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GastoPersonal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    CategoriaPersonalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Frecuencia = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DiaPago = table.Column<int>(type: "int", nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CuentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ProximaEjecucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GastoPersonal", x => x.Id);
                    table.UniqueConstraint("AK_GastoPersonal_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_GastoPersonal_Espacio", "[Espacio] = 'Personal'");
                    table.CheckConstraint("CK_GastoPersonal_Pago", "[Monto] > 0 AND ([DiaPago] IS NULL OR [DiaPago] BETWEEN 1 AND 31)");
                    table.ForeignKey(
                        name: "FK_GastoPersonal_CategoriaPersonal_UserId_CategoriaPersonalId",
                        columns: x => new { x.UserId, x.CategoriaPersonalId },
                        principalTable: "CategoriaPersonal",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_GastoPersonal_Cuenta_UserId_Espacio_CuentaId",
                        columns: x => new { x.UserId, x.Espacio, x.CuentaId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Espacio", "Id" });
                    table.ForeignKey(
                        name: "FK_GastoPersonal_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IngresoPersonal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Frecuencia = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DiaCobro = table.Column<int>(type: "int", nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CuentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CategoriaPersonalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProximaEjecucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngresoPersonal", x => x.Id);
                    table.UniqueConstraint("AK_IngresoPersonal_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_IngresoPersonal_Cobro", "[Monto] > 0 AND ([DiaCobro] IS NULL OR [DiaCobro] BETWEEN 1 AND 31)");
                    table.CheckConstraint("CK_IngresoPersonal_Espacio", "[Espacio] = 'Personal'");
                    table.ForeignKey(
                        name: "FK_IngresoPersonal_CategoriaPersonal_UserId_CategoriaPersonalId",
                        columns: x => new { x.UserId, x.CategoriaPersonalId },
                        principalTable: "CategoriaPersonal",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_IngresoPersonal_Cuenta_UserId_Espacio_CuentaId",
                        columns: x => new { x.UserId, x.Espacio, x.CuentaId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Espacio", "Id" });
                    table.ForeignKey(
                        name: "FK_IngresoPersonal_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Transferencia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaOrigenId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaDestinoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transferencia", x => x.Id);
                    table.UniqueConstraint("AK_Transferencia_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Transferencia_Importe", "[Monto] > 0 AND [CuentaOrigenId] <> [CuentaDestinoId]");
                    table.ForeignKey(
                        name: "FK_Transferencia_Cuenta_UserId_CuentaDestinoId",
                        columns: x => new { x.UserId, x.CuentaDestinoId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Transferencia_Cuenta_UserId_CuentaOrigenId",
                        columns: x => new { x.UserId, x.CuentaOrigenId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Transferencia_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Compra",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Comprobante = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Condicion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CuentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Situacion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AdjuntoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AnuladaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Compra", x => x.Id);
                    table.UniqueConstraint("AK_Compra_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Compra_Espacio", "[Espacio] = 'Negocio'");
                    table.CheckConstraint("CK_Compra_Pago", "[Total] > 0 AND (([Condicion] = 'Contado' AND [CuentaId] IS NOT NULL)\nOR ([Condicion] <> 'Contado' AND [CuentaId] IS NULL))");
                    table.ForeignKey(
                        name: "FK_Compra_Archivo_UserId_AdjuntoId",
                        columns: x => new { x.UserId, x.AdjuntoId },
                        principalTable: "Archivo",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Compra_Cuenta_UserId_Espacio_CuentaId",
                        columns: x => new { x.UserId, x.Espacio, x.CuentaId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Espacio", "Id" });
                    table.ForeignKey(
                        name: "FK_Compra_Proveedor_UserId_ProveedorId",
                        columns: x => new { x.UserId, x.ProveedorId },
                        principalTable: "Proveedor",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Compra_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MateriaPrima",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Unidad = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Costo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StockInicial = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Stock = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StockMinimo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MateriaPrima", x => x.Id);
                    table.UniqueConstraint("AK_MateriaPrima_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_MateriaPrima_Stock", "[Stock] >= 0 AND [StockInicial] >= 0 AND [StockMinimo] >= 0 AND [Costo] >= 0");
                    table.ForeignKey(
                        name: "FK_MateriaPrima_Proveedor_UserId_ProveedorId",
                        columns: x => new { x.UserId, x.ProveedorId },
                        principalTable: "Proveedor",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MateriaPrima_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Producto",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sku = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    CategoriaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Ubicacion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Costo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StockInicial = table.Column<int>(type: "int", nullable: false),
                    Stock = table.Column<int>(type: "int", nullable: false),
                    StockMinimo = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Producto", x => x.Id);
                    table.UniqueConstraint("AK_Producto_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Producto_Precios", "[Costo] >= 0 AND [Precio] > [Costo]");
                    table.CheckConstraint("CK_Producto_Stock", "[Stock] >= 0 AND [StockInicial] >= 0 AND [StockMinimo] >= 0");
                    table.ForeignKey(
                        name: "FK_Producto_Categoria_UserId_CategoriaId",
                        columns: x => new { x.UserId, x.CategoriaId },
                        principalTable: "Categoria",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Producto_Proveedor_UserId_ProveedorId",
                        columns: x => new { x.UserId, x.ProveedorId },
                        principalTable: "Proveedor",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Producto_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PedidoHistorialEstado",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PedidoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Situacion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidoHistorialEstado", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PedidoHistorialEstado_Pedido_UserId_PedidoId",
                        columns: x => new { x.UserId, x.PedidoId },
                        principalTable: "Pedido",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_PedidoHistorialEstado_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Venta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    ClienteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PedidoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Vencimiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BaseImponible = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Igv = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendiente = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    MontoRecibido = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Vuelto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Situacion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AnuladaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Venta", x => x.Id);
                    table.UniqueConstraint("AK_Venta_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Venta_Montos", "[Subtotal] >= 0 AND [Descuento] BETWEEN 0 AND [Subtotal]\nAND [SaldoPendiente] BETWEEN 0 AND [Total] AND [MontoRecibido] >= 0\nAND [Vuelto] BETWEEN 0 AND [MontoRecibido] AND [Igv] >= 0 AND [BaseImponible] >= 0\nAND ROUND([BaseImponible] + [Igv], 2) = [Total]");
                    table.ForeignKey(
                        name: "FK_Venta_Cliente_UserId_ClienteId",
                        columns: x => new { x.UserId, x.ClienteId },
                        principalTable: "Cliente",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Venta_Pedido_UserId_PedidoId",
                        columns: x => new { x.UserId, x.PedidoId },
                        principalTable: "Pedido",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Venta_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CuentaPorPagar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompraId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Vencimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendiente = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PagadaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentaPorPagar", x => x.Id);
                    table.UniqueConstraint("AK_CuentaPorPagar_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_CuentaPorPagar_Saldo", "[Total] > 0 AND [SaldoPendiente] BETWEEN 0 AND [Total]");
                    table.ForeignKey(
                        name: "FK_CuentaPorPagar_Compra_UserId_CompraId",
                        columns: x => new { x.UserId, x.CompraId },
                        principalTable: "Compra",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_CuentaPorPagar_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CompraDetalle",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompraId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MateriaPrimaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Cantidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompraDetalle", x => x.Id);
                    table.CheckConstraint("CK_CompraDetalle_Articulo", "([ProductoId] IS NOT NULL AND [MateriaPrimaId] IS NULL) OR\n([ProductoId] IS NULL AND [MateriaPrimaId] IS NOT NULL)");
                    table.CheckConstraint("CK_CompraDetalle_Tipo", "([Tipo] = 'Producto' AND [ProductoId] IS NOT NULL) OR ([Tipo] = 'MateriaPrima' AND [MateriaPrimaId] IS NOT NULL)");
                    table.CheckConstraint("CK_CompraDetalle_Valores", "[Cantidad] > 0 AND [CostoUnitario] > 0 AND [Total] > 0");
                    table.ForeignKey(
                        name: "FK_CompraDetalle_Compra_UserId_CompraId",
                        columns: x => new { x.UserId, x.CompraId },
                        principalTable: "Compra",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_CompraDetalle_MateriaPrima_UserId_MateriaPrimaId",
                        columns: x => new { x.UserId, x.MateriaPrimaId },
                        principalTable: "MateriaPrima",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_CompraDetalle_Producto_UserId_ProductoId",
                        columns: x => new { x.UserId, x.ProductoId },
                        principalTable: "Producto",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_CompraDetalle_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PedidoDetalle",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PedidoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidoDetalle", x => x.Id);
                    table.CheckConstraint("CK_PedidoDetalle_Linea", "[Cantidad] > 0 AND [PrecioUnitario] > 0 AND [Total] > 0");
                    table.ForeignKey(
                        name: "FK_PedidoDetalle_Pedido_UserId_PedidoId",
                        columns: x => new { x.UserId, x.PedidoId },
                        principalTable: "Pedido",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_PedidoDetalle_Producto_UserId_ProductoId",
                        columns: x => new { x.UserId, x.ProductoId },
                        principalTable: "Producto",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_PedidoDetalle_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductoImagen",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MedianaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MiniaturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Principal = table.Column<bool>(type: "bit", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductoImagen", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductoImagen_Archivo_UserId_MedianaId",
                        columns: x => new { x.UserId, x.MedianaId },
                        principalTable: "Archivo",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_ProductoImagen_Archivo_UserId_MiniaturaId",
                        columns: x => new { x.UserId, x.MiniaturaId },
                        principalTable: "Archivo",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_ProductoImagen_Archivo_UserId_OriginalId",
                        columns: x => new { x.UserId, x.OriginalId },
                        principalTable: "Archivo",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_ProductoImagen_Producto_UserId_ProductoId",
                        columns: x => new { x.UserId, x.ProductoId },
                        principalTable: "Producto",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_ProductoImagen_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Receta",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Rendimiento = table.Column<int>(type: "int", nullable: false),
                    ManoObra = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostosIndirectos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Receta", x => x.Id);
                    table.UniqueConstraint("AK_Receta_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Receta_Costeo", "[Rendimiento] > 0 AND [ManoObra] >= 0 AND [CostosIndirectos] >= 0");
                    table.ForeignKey(
                        name: "FK_Receta_Producto_UserId_ProductoId",
                        columns: x => new { x.UserId, x.ProductoId },
                        principalTable: "Producto",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Receta_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Cobro",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PedidoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CuentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EsAnticipo = table.Column<bool>(type: "bit", nullable: false),
                    AnuladoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cobro", x => x.Id);
                    table.UniqueConstraint("AK_Cobro_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Cobro_Documento", "[Monto] > 0 AND (([VentaId] IS NOT NULL AND [PedidoId] IS NULL AND [EsAnticipo] = 0)\n    OR ([VentaId] IS NULL AND [PedidoId] IS NOT NULL))");
                    table.CheckConstraint("CK_Cobro_Espacio", "[Espacio] = 'Negocio'");
                    table.ForeignKey(
                        name: "FK_Cobro_Cuenta_UserId_Espacio_CuentaId",
                        columns: x => new { x.UserId, x.Espacio, x.CuentaId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Espacio", "Id" });
                    table.ForeignKey(
                        name: "FK_Cobro_Pedido_UserId_PedidoId",
                        columns: x => new { x.UserId, x.PedidoId },
                        principalTable: "Pedido",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Cobro_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Cobro_Venta_UserId_VentaId",
                        columns: x => new { x.UserId, x.VentaId },
                        principalTable: "Venta",
                        principalColumns: new[] { "UserId", "Id" });
                });

            migrationBuilder.CreateTable(
                name: "VentaDetalle",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentaDetalle", x => x.Id);
                    table.UniqueConstraint("AK_VentaDetalle_UserId_VentaId_ProductoId", x => new { x.UserId, x.VentaId, x.ProductoId });
                    table.CheckConstraint("CK_VentaDetalle_Linea", "[Cantidad] > 0 AND [CostoUnitario] >= 0 AND [PrecioUnitario] > 0 AND [Descuento] >= 0 AND [Total] >= 0");
                    table.ForeignKey(
                        name: "FK_VentaDetalle_Producto_UserId_ProductoId",
                        columns: x => new { x.UserId, x.ProductoId },
                        principalTable: "Producto",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_VentaDetalle_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VentaDetalle_Venta_UserId_VentaId",
                        columns: x => new { x.UserId, x.VentaId },
                        principalTable: "Venta",
                        principalColumns: new[] { "UserId", "Id" });
                });

            migrationBuilder.CreateTable(
                name: "PagoProveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaPorPagarId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AnuladoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagoProveedor", x => x.Id);
                    table.UniqueConstraint("AK_PagoProveedor_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_PagoProveedor_Espacio", "[Espacio] = 'Negocio'");
                    table.CheckConstraint("CK_PagoProveedor_Monto", "[Monto] > 0");
                    table.ForeignKey(
                        name: "FK_PagoProveedor_CuentaPorPagar_UserId_CuentaPorPagarId",
                        columns: x => new { x.UserId, x.CuentaPorPagarId },
                        principalTable: "CuentaPorPagar",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_PagoProveedor_Cuenta_UserId_Espacio_CuentaId",
                        columns: x => new { x.UserId, x.Espacio, x.CuentaId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Espacio", "Id" });
                    table.ForeignKey(
                        name: "FK_PagoProveedor_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LoteProduccion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecetaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroLotes = table.Column<int>(type: "int", nullable: false),
                    UnidadesPlanificadas = table.Column<int>(type: "int", nullable: false),
                    UnidadesObtenidas = table.Column<int>(type: "int", nullable: false),
                    Desperdicio = table.Column<int>(type: "int", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: true),
                    Responsable = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CostoTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Situacion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    TerminadoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoteProduccion", x => x.Id);
                    table.UniqueConstraint("AK_LoteProduccion_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_LoteProduccion_Unidades", "[NumeroLotes] > 0 AND [UnidadesPlanificadas] > 0 AND [UnidadesObtenidas] >= 0\nAND [Desperdicio] >= 0 AND [CostoTotal] >= 0");
                    table.ForeignKey(
                        name: "FK_LoteProduccion_Receta_UserId_RecetaId",
                        columns: x => new { x.UserId, x.RecetaId },
                        principalTable: "Receta",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_LoteProduccion_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RecetaInsumo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecetaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MateriaPrimaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecetaInsumo", x => x.Id);
                    table.CheckConstraint("CK_RecetaInsumo_Cantidad", "[Cantidad] > 0");
                    table.ForeignKey(
                        name: "FK_RecetaInsumo_MateriaPrima_UserId_MateriaPrimaId",
                        columns: x => new { x.UserId, x.MateriaPrimaId },
                        principalTable: "MateriaPrima",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_RecetaInsumo_Receta_UserId_RecetaId",
                        columns: x => new { x.UserId, x.RecetaId },
                        principalTable: "Receta",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_RecetaInsumo_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Devolucion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PedidoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Solucion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ReingresarStock = table.Column<bool>(type: "bit", nullable: false),
                    Situacion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResueltaEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Devolucion", x => x.Id);
                    table.UniqueConstraint("AK_Devolucion_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_Devolucion_Documento", "[Monto] >= 0 AND (\n([VentaId] IS NOT NULL AND [ProductoId] IS NOT NULL AND [PedidoId] IS NULL AND [Cantidad] > 0)\nOR ([PedidoId] IS NOT NULL AND [VentaId] IS NULL AND [ProductoId] IS NULL AND [Cantidad] = 0 AND [ReingresarStock] = 0))");
                    table.ForeignKey(
                        name: "FK_Devolucion_Pedido_UserId_PedidoId",
                        columns: x => new { x.UserId, x.PedidoId },
                        principalTable: "Pedido",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_Devolucion_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Devolucion_VentaDetalle_UserId_VentaId_ProductoId",
                        columns: x => new { x.UserId, x.VentaId, x.ProductoId },
                        principalTable: "VentaDetalle",
                        principalColumns: new[] { "UserId", "VentaId", "ProductoId" });
                });

            migrationBuilder.CreateTable(
                name: "MovimientoFinanciero",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Espacio = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CategoriaFinancieraId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CategoriaPersonalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Monto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SaldoResultante = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ComprobanteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Recurrente = table.Column<bool>(type: "bit", nullable: false),
                    ProximaEjecucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnuladoEn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MovimientoOrigenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CobroId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CompraId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PagoProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DevolucionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TransferenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IngresoPersonalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GastoPersonalId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientoFinanciero", x => x.Id);
                    table.UniqueConstraint("AK_MovimientoFinanciero_UserId_Id", x => new { x.UserId, x.Id });
                    table.CheckConstraint("CK_MovimientoFinanciero_Monto", "[Monto] > 0 AND [SaldoResultante] >= 0");
                    table.CheckConstraint("CK_MovimientoFinanciero_Origen", "([Espacio] = 'Negocio' AND [CategoriaPersonalId] IS NULL AND [IngresoPersonalId] IS NULL AND [GastoPersonalId] IS NULL)\nOR ([Espacio] = 'Personal' AND [CategoriaFinancieraId] IS NULL AND [CobroId] IS NULL\n    AND [CompraId] IS NULL AND [PagoProveedorId] IS NULL AND [DevolucionId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_Archivo_UserId_ComprobanteId",
                        columns: x => new { x.UserId, x.ComprobanteId },
                        principalTable: "Archivo",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_CategoriaFinanciera_UserId_CategoriaFinancieraId",
                        columns: x => new { x.UserId, x.CategoriaFinancieraId },
                        principalTable: "CategoriaFinanciera",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_CategoriaPersonal_UserId_CategoriaPersonalId",
                        columns: x => new { x.UserId, x.CategoriaPersonalId },
                        principalTable: "CategoriaPersonal",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_Cobro_UserId_CobroId",
                        columns: x => new { x.UserId, x.CobroId },
                        principalTable: "Cobro",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_Compra_UserId_CompraId",
                        columns: x => new { x.UserId, x.CompraId },
                        principalTable: "Compra",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_Cuenta_UserId_Espacio_CuentaId",
                        columns: x => new { x.UserId, x.Espacio, x.CuentaId },
                        principalTable: "Cuenta",
                        principalColumns: new[] { "UserId", "Espacio", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_Devolucion_UserId_DevolucionId",
                        columns: x => new { x.UserId, x.DevolucionId },
                        principalTable: "Devolucion",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_GastoPersonal_UserId_GastoPersonalId",
                        columns: x => new { x.UserId, x.GastoPersonalId },
                        principalTable: "GastoPersonal",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_IngresoPersonal_UserId_IngresoPersonalId",
                        columns: x => new { x.UserId, x.IngresoPersonalId },
                        principalTable: "IngresoPersonal",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_MovimientoFinanciero_UserId_MovimientoOrigenId",
                        columns: x => new { x.UserId, x.MovimientoOrigenId },
                        principalTable: "MovimientoFinanciero",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_PagoProveedor_UserId_PagoProveedorId",
                        columns: x => new { x.UserId, x.PagoProveedorId },
                        principalTable: "PagoProveedor",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_Transferencia_UserId_TransferenciaId",
                        columns: x => new { x.UserId, x.TransferenciaId },
                        principalTable: "Transferencia",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoFinanciero_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MovimientoInventario",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MateriaPrimaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StockResultante = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostoUnitario = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CompraId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    VentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LoteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AjusteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DevolucionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientoInventario", x => x.Id);
                    table.CheckConstraint("CK_MovimientoInventario_Articulo", "([ProductoId] IS NOT NULL AND [MateriaPrimaId] IS NULL) OR\n([ProductoId] IS NULL AND [MateriaPrimaId] IS NOT NULL)");
                    table.CheckConstraint("CK_MovimientoInventario_Origen", "(CASE WHEN [VentaId] IS NULL THEN 0 ELSE 1 END +\n CASE WHEN [CompraId] IS NULL THEN 0 ELSE 1 END +\n CASE WHEN [LoteId] IS NULL THEN 0 ELSE 1 END +\n CASE WHEN [AjusteId] IS NULL THEN 0 ELSE 1 END +\n CASE WHEN [DevolucionId] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.CheckConstraint("CK_MovimientoInventario_Valores", "[Cantidad] <> 0 AND [StockResultante] >= 0 AND [CostoUnitario] >= 0");
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_AjusteInventario_UserId_AjusteId",
                        columns: x => new { x.UserId, x.AjusteId },
                        principalTable: "AjusteInventario",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_Compra_UserId_CompraId",
                        columns: x => new { x.UserId, x.CompraId },
                        principalTable: "Compra",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_Devolucion_UserId_DevolucionId",
                        columns: x => new { x.UserId, x.DevolucionId },
                        principalTable: "Devolucion",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_LoteProduccion_UserId_LoteId",
                        columns: x => new { x.UserId, x.LoteId },
                        principalTable: "LoteProduccion",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_MateriaPrima_UserId_MateriaPrimaId",
                        columns: x => new { x.UserId, x.MateriaPrimaId },
                        principalTable: "MateriaPrima",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_Producto_UserId_ProductoId",
                        columns: x => new { x.UserId, x.ProductoId },
                        principalTable: "Producto",
                        principalColumns: new[] { "UserId", "Id" });
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_Usuario_UserId",
                        column: x => x.UserId,
                        principalTable: "Usuario",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MovimientoInventario_Venta_UserId_VentaId",
                        columns: x => new { x.UserId, x.VentaId },
                        principalTable: "Venta",
                        principalColumns: new[] { "UserId", "Id" });
                });

            migrationBuilder.CreateIndex(
                name: "IX_AjusteInventario_UserId_Estado",
                table: "AjusteInventario",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_AjusteInventario_UserId_Fecha",
                table: "AjusteInventario",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_AjusteInventario_UserId_ProductoId",
                table: "AjusteInventario",
                columns: new[] { "UserId", "ProductoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Archivo_UserId_Clave",
                table: "Archivo",
                columns: new[] { "UserId", "Clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Archivo_UserId_Estado",
                table: "Archivo",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Categoria_UserId_Estado",
                table: "Categoria",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Categoria_UserId_Nombre",
                table: "Categoria",
                columns: new[] { "UserId", "Nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaFinanciera_UserId_Estado",
                table: "CategoriaFinanciera",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaFinanciera_UserId_Nombre",
                table: "CategoriaFinanciera",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaPersonal_UserId_Estado",
                table: "CategoriaPersonal",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaPersonal_UserId_Nombre",
                table: "CategoriaPersonal",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_CierreCaja_UserId_Espacio_CuentaId",
                table: "CierreCaja",
                columns: new[] { "UserId", "Espacio", "CuentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_CierreCaja_UserId_Estado",
                table: "CierreCaja",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CierreCaja_UserId_Fecha",
                table: "CierreCaja",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_UserId_Estado",
                table: "Cliente",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_UserId_Nombre",
                table: "Cliente",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_Cobro_UserId_Espacio_CuentaId",
                table: "Cobro",
                columns: new[] { "UserId", "Espacio", "CuentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Cobro_UserId_Estado",
                table: "Cobro",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Cobro_UserId_Fecha",
                table: "Cobro",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Cobro_UserId_PedidoId",
                table: "Cobro",
                columns: new[] { "UserId", "PedidoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Cobro_UserId_VentaId",
                table: "Cobro",
                columns: new[] { "UserId", "VentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_CodigoRecuperacion_UserId_Estado",
                table: "CodigoRecuperacion",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CodigoRecuperacion_UserId_ExpiraEn",
                table: "CodigoRecuperacion",
                columns: new[] { "UserId", "ExpiraEn" });

            migrationBuilder.CreateIndex(
                name: "IX_Compra_UserId_AdjuntoId",
                table: "Compra",
                columns: new[] { "UserId", "AdjuntoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Compra_UserId_Espacio_CuentaId",
                table: "Compra",
                columns: new[] { "UserId", "Espacio", "CuentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Compra_UserId_Estado",
                table: "Compra",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Compra_UserId_Fecha",
                table: "Compra",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Compra_UserId_ProveedorId_Comprobante",
                table: "Compra",
                columns: new[] { "UserId", "ProveedorId", "Comprobante" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompraDetalle_UserId_CompraId",
                table: "CompraDetalle",
                columns: new[] { "UserId", "CompraId" });

            migrationBuilder.CreateIndex(
                name: "IX_CompraDetalle_UserId_Estado",
                table: "CompraDetalle",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CompraDetalle_UserId_MateriaPrimaId",
                table: "CompraDetalle",
                columns: new[] { "UserId", "MateriaPrimaId" });

            migrationBuilder.CreateIndex(
                name: "IX_CompraDetalle_UserId_ProductoId",
                table: "CompraDetalle",
                columns: new[] { "UserId", "ProductoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Cuenta_UserId_Estado",
                table: "Cuenta",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Cuenta_UserId_Nombre",
                table: "Cuenta",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_UserId_CompraId",
                table: "CuentaPorPagar",
                columns: new[] { "UserId", "CompraId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_UserId_Estado",
                table: "CuentaPorPagar",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_UserId_Vencimiento",
                table: "CuentaPorPagar",
                columns: new[] { "UserId", "Vencimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_Devolucion_UserId_Estado",
                table: "Devolucion",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Devolucion_UserId_Fecha",
                table: "Devolucion",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Devolucion_UserId_PedidoId",
                table: "Devolucion",
                columns: new[] { "UserId", "PedidoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Devolucion_UserId_VentaId_ProductoId",
                table: "Devolucion",
                columns: new[] { "UserId", "VentaId", "ProductoId" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoHormiga_UserId_Anio_Mes",
                table: "GastoHormiga",
                columns: new[] { "UserId", "Anio", "Mes" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoHormiga_UserId_CategoriaPersonalId",
                table: "GastoHormiga",
                columns: new[] { "UserId", "CategoriaPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoHormiga_UserId_Estado",
                table: "GastoHormiga",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoPersonal_UserId_CategoriaPersonalId",
                table: "GastoPersonal",
                columns: new[] { "UserId", "CategoriaPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoPersonal_UserId_Espacio_CuentaId",
                table: "GastoPersonal",
                columns: new[] { "UserId", "Espacio", "CuentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoPersonal_UserId_Estado",
                table: "GastoPersonal",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoPersonal_UserId_Fecha",
                table: "GastoPersonal",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_GastoPersonal_UserId_ProximaEjecucion",
                table: "GastoPersonal",
                columns: new[] { "UserId", "ProximaEjecucion" });

            migrationBuilder.CreateIndex(
                name: "IX_IngresoPersonal_UserId_CategoriaPersonalId",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "CategoriaPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_IngresoPersonal_UserId_Espacio_CuentaId",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "Espacio", "CuentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_IngresoPersonal_UserId_Estado",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_IngresoPersonal_UserId_Fecha",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_IngresoPersonal_UserId_Nombre",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_IngresoPersonal_UserId_ProximaEjecucion",
                table: "IngresoPersonal",
                columns: new[] { "UserId", "ProximaEjecucion" });

            migrationBuilder.CreateIndex(
                name: "IX_LoteProduccion_UserId_Estado",
                table: "LoteProduccion",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_LoteProduccion_UserId_Fecha",
                table: "LoteProduccion",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_LoteProduccion_UserId_RecetaId",
                table: "LoteProduccion",
                columns: new[] { "UserId", "RecetaId" });

            migrationBuilder.CreateIndex(
                name: "IX_MateriaPrima_UserId_Estado",
                table: "MateriaPrima",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_MateriaPrima_UserId_Nombre",
                table: "MateriaPrima",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_MateriaPrima_UserId_ProveedorId",
                table: "MateriaPrima",
                columns: new[] { "UserId", "ProveedorId" });

            migrationBuilder.CreateIndex(
                name: "IX_MetaAhorro_UserId_Estado",
                table: "MetaAhorro",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_MetaAhorro_UserId_Fecha",
                table: "MetaAhorro",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MetaAhorro_UserId_Nombre",
                table: "MetaAhorro",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_CategoriaFinancieraId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "CategoriaFinancieraId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_CategoriaPersonalId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "CategoriaPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_CobroId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "CobroId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_CompraId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "CompraId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_ComprobanteId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "ComprobanteId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_CuentaId_Fecha",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "CuentaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_DevolucionId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "DevolucionId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_Espacio_CuentaId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "Espacio", "CuentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_Espacio_Fecha",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "Espacio", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_Estado",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_Fecha",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_GastoPersonalId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "GastoPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_IngresoPersonalId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "IngresoPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_MovimientoOrigenId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "MovimientoOrigenId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_PagoProveedorId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "PagoProveedorId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_ProximaEjecucion",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "ProximaEjecucion" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoFinanciero_UserId_TransferenciaId",
                table: "MovimientoFinanciero",
                columns: new[] { "UserId", "TransferenciaId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_AjusteId",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "AjusteId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_CompraId",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "CompraId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_DevolucionId",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "DevolucionId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_Estado",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_Fecha",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_LoteId",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "LoteId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_MateriaPrimaId",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "MateriaPrimaId" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_ProductoId_Fecha",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "ProductoId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoInventario_UserId_VentaId",
                table: "MovimientoInventario",
                columns: new[] { "UserId", "VentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Negocio_UserId",
                table: "Negocio",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Negocio_UserId_Estado",
                table: "Negocio",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Negocio_UserId_LogoId",
                table: "Negocio",
                columns: new[] { "UserId", "LogoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Negocio_UserId_Nombre",
                table: "Negocio",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_Notificacion_UserId_Espacio_LeidaEn_CreatedAt",
                table: "Notificacion",
                columns: new[] { "UserId", "Espacio", "LeidaEn", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notificacion_UserId_Estado",
                table: "Notificacion",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_PagoProveedor_UserId_CuentaPorPagarId",
                table: "PagoProveedor",
                columns: new[] { "UserId", "CuentaPorPagarId" });

            migrationBuilder.CreateIndex(
                name: "IX_PagoProveedor_UserId_Espacio_CuentaId",
                table: "PagoProveedor",
                columns: new[] { "UserId", "Espacio", "CuentaId" });

            migrationBuilder.CreateIndex(
                name: "IX_PagoProveedor_UserId_Estado",
                table: "PagoProveedor",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_PagoProveedor_UserId_Fecha",
                table: "PagoProveedor",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Pedido_UserId_ClienteId",
                table: "Pedido",
                columns: new[] { "UserId", "ClienteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Pedido_UserId_Estado",
                table: "Pedido",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Pedido_UserId_Fecha",
                table: "Pedido",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Pedido_UserId_Numero",
                table: "Pedido",
                columns: new[] { "UserId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pedido_UserId_Situacion_FechaEntrega",
                table: "Pedido",
                columns: new[] { "UserId", "Situacion", "FechaEntrega" });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoDetalle_UserId_Estado",
                table: "PedidoDetalle",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoDetalle_UserId_PedidoId",
                table: "PedidoDetalle",
                columns: new[] { "UserId", "PedidoId" });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoDetalle_UserId_ProductoId",
                table: "PedidoDetalle",
                columns: new[] { "UserId", "ProductoId" });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoHistorialEstado_UserId_Estado",
                table: "PedidoHistorialEstado",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoHistorialEstado_UserId_Fecha",
                table: "PedidoHistorialEstado",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoHistorialEstado_UserId_PedidoId",
                table: "PedidoHistorialEstado",
                columns: new[] { "UserId", "PedidoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Preferencias_UserId",
                table: "Preferencias",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Preferencias_UserId_Estado",
                table: "Preferencias",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Presupuesto_UserId_Anio_Mes_CategoriaPersonalId",
                table: "Presupuesto",
                columns: new[] { "UserId", "Anio", "Mes", "CategoriaPersonalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Presupuesto_UserId_CategoriaPersonalId",
                table: "Presupuesto",
                columns: new[] { "UserId", "CategoriaPersonalId" });

            migrationBuilder.CreateIndex(
                name: "IX_Presupuesto_UserId_Estado",
                table: "Presupuesto",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Producto_UserId_CategoriaId",
                table: "Producto",
                columns: new[] { "UserId", "CategoriaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Producto_UserId_Estado",
                table: "Producto",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Producto_UserId_Nombre",
                table: "Producto",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_Producto_UserId_ProveedorId",
                table: "Producto",
                columns: new[] { "UserId", "ProveedorId" });

            migrationBuilder.CreateIndex(
                name: "IX_Producto_UserId_Sku",
                table: "Producto",
                columns: new[] { "UserId", "Sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductoImagen_UserId_Estado",
                table: "ProductoImagen",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductoImagen_UserId_MedianaId",
                table: "ProductoImagen",
                columns: new[] { "UserId", "MedianaId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductoImagen_UserId_MiniaturaId",
                table: "ProductoImagen",
                columns: new[] { "UserId", "MiniaturaId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductoImagen_UserId_OriginalId",
                table: "ProductoImagen",
                columns: new[] { "UserId", "OriginalId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductoImagen_UserId_ProductoId",
                table: "ProductoImagen",
                columns: new[] { "UserId", "ProductoId" },
                unique: true,
                filter: "[Principal] = 1 AND [Estado] = 'Activo'");

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_UserId_Estado",
                table: "Proveedor",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_UserId_RazonSocial",
                table: "Proveedor",
                columns: new[] { "UserId", "RazonSocial" });

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_UserId_Ruc",
                table: "Proveedor",
                columns: new[] { "UserId", "Ruc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Receta_UserId_Estado",
                table: "Receta",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Receta_UserId_Nombre",
                table: "Receta",
                columns: new[] { "UserId", "Nombre" });

            migrationBuilder.CreateIndex(
                name: "IX_Receta_UserId_ProductoId",
                table: "Receta",
                columns: new[] { "UserId", "ProductoId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecetaInsumo_UserId_Estado",
                table: "RecetaInsumo",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_RecetaInsumo_UserId_MateriaPrimaId",
                table: "RecetaInsumo",
                columns: new[] { "UserId", "MateriaPrimaId" });

            migrationBuilder.CreateIndex(
                name: "IX_RecetaInsumo_UserId_RecetaId_MateriaPrimaId",
                table: "RecetaInsumo",
                columns: new[] { "UserId", "RecetaId", "MateriaPrimaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Recordatorio_UserId_Estado",
                table: "Recordatorio",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Recordatorio_UserId_Fecha",
                table: "Recordatorio",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_TokenHash",
                table: "RefreshToken",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_UserId_Estado",
                table: "RefreshToken",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_UserId_FamiliaId",
                table: "RefreshToken",
                columns: new[] { "UserId", "FamiliaId" });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_UserId_ReemplazadoPorId",
                table: "RefreshToken",
                columns: new[] { "UserId", "ReemplazadoPorId" });

            migrationBuilder.CreateIndex(
                name: "IX_Transferencia_UserId_CuentaDestinoId",
                table: "Transferencia",
                columns: new[] { "UserId", "CuentaDestinoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Transferencia_UserId_CuentaOrigenId",
                table: "Transferencia",
                columns: new[] { "UserId", "CuentaOrigenId" });

            migrationBuilder.CreateIndex(
                name: "IX_Transferencia_UserId_Estado",
                table: "Transferencia",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Transferencia_UserId_Fecha",
                table: "Transferencia",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_Correo",
                table: "Usuario",
                column: "Correo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_Id_AvatarId",
                table: "Usuario",
                columns: new[] { "Id", "AvatarId" });

            migrationBuilder.CreateIndex(
                name: "IX_Venta_UserId_ClienteId",
                table: "Venta",
                columns: new[] { "UserId", "ClienteId" });

            migrationBuilder.CreateIndex(
                name: "IX_Venta_UserId_Estado",
                table: "Venta",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Venta_UserId_Fecha",
                table: "Venta",
                columns: new[] { "UserId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Venta_UserId_Numero",
                table: "Venta",
                columns: new[] { "UserId", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Venta_UserId_PedidoId",
                table: "Venta",
                columns: new[] { "UserId", "PedidoId" });

            migrationBuilder.CreateIndex(
                name: "IX_Venta_UserId_Situacion_Fecha",
                table: "Venta",
                columns: new[] { "UserId", "Situacion", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Venta_UserId_Vencimiento",
                table: "Venta",
                columns: new[] { "UserId", "Vencimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_VentaDetalle_UserId_Estado",
                table: "VentaDetalle",
                columns: new[] { "UserId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_VentaDetalle_UserId_ProductoId",
                table: "VentaDetalle",
                columns: new[] { "UserId", "ProductoId" });

            migrationBuilder.AddForeignKey(
                name: "FK_AjusteInventario_Producto_UserId_ProductoId",
                table: "AjusteInventario",
                columns: new[] { "UserId", "ProductoId" },
                principalTable: "Producto",
                principalColumns: new[] { "UserId", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_AjusteInventario_Usuario_UserId",
                table: "AjusteInventario",
                column: "UserId",
                principalTable: "Usuario",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Archivo_Usuario_UserId",
                table: "Archivo",
                column: "UserId",
                principalTable: "Usuario",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Archivo_Usuario_UserId",
                table: "Archivo");

            migrationBuilder.DropTable(
                name: "CierreCaja");

            migrationBuilder.DropTable(
                name: "CodigoRecuperacion");

            migrationBuilder.DropTable(
                name: "CompraDetalle");

            migrationBuilder.DropTable(
                name: "GastoHormiga");

            migrationBuilder.DropTable(
                name: "MetaAhorro");

            migrationBuilder.DropTable(
                name: "MovimientoFinanciero");

            migrationBuilder.DropTable(
                name: "MovimientoInventario");

            migrationBuilder.DropTable(
                name: "Negocio");

            migrationBuilder.DropTable(
                name: "Notificacion");

            migrationBuilder.DropTable(
                name: "PedidoDetalle");

            migrationBuilder.DropTable(
                name: "PedidoHistorialEstado");

            migrationBuilder.DropTable(
                name: "Preferencias");

            migrationBuilder.DropTable(
                name: "Presupuesto");

            migrationBuilder.DropTable(
                name: "ProductoImagen");

            migrationBuilder.DropTable(
                name: "RecetaInsumo");

            migrationBuilder.DropTable(
                name: "Recordatorio");

            migrationBuilder.DropTable(
                name: "RefreshToken");

            migrationBuilder.DropTable(
                name: "CategoriaFinanciera");

            migrationBuilder.DropTable(
                name: "Cobro");

            migrationBuilder.DropTable(
                name: "GastoPersonal");

            migrationBuilder.DropTable(
                name: "IngresoPersonal");

            migrationBuilder.DropTable(
                name: "PagoProveedor");

            migrationBuilder.DropTable(
                name: "Transferencia");

            migrationBuilder.DropTable(
                name: "AjusteInventario");

            migrationBuilder.DropTable(
                name: "Devolucion");

            migrationBuilder.DropTable(
                name: "LoteProduccion");

            migrationBuilder.DropTable(
                name: "MateriaPrima");

            migrationBuilder.DropTable(
                name: "CategoriaPersonal");

            migrationBuilder.DropTable(
                name: "CuentaPorPagar");

            migrationBuilder.DropTable(
                name: "VentaDetalle");

            migrationBuilder.DropTable(
                name: "Receta");

            migrationBuilder.DropTable(
                name: "Compra");

            migrationBuilder.DropTable(
                name: "Venta");

            migrationBuilder.DropTable(
                name: "Producto");

            migrationBuilder.DropTable(
                name: "Cuenta");

            migrationBuilder.DropTable(
                name: "Pedido");

            migrationBuilder.DropTable(
                name: "Categoria");

            migrationBuilder.DropTable(
                name: "Proveedor");

            migrationBuilder.DropTable(
                name: "Cliente");

            migrationBuilder.DropTable(
                name: "Usuario");

            migrationBuilder.DropTable(
                name: "Archivo");
        }
    }
}
