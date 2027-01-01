-- Gestión360 | SQL Server 2022 | Instalación de desarrollo con NeoGear Perú
-- Ejecutar completo en una ventana nueva de SSMS. Requiere permiso para crear la base.
-- Si Gestion360Final ya tiene tablas, la instalación se detiene sin sustituirlas.
-- Datos de ejemplo de julio a diciembre de 2026. No publicar la cuenta demo en producción.
IF DB_ID(N'Gestion360Final') IS NULL AND @@TRANCOUNT=0
    EXEC(N'CREATE DATABASE [Gestion360Final]');
GO
USE [Gestion360Final];
GO
IF DB_NAME() <> N'Gestion360Final' OR @@TRANCOUNT<>0 OR SCHEMA_NAME()<>N'dbo' OR ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CONTROL'),0)<>1
    THROW 50001, N'Abra una sesión nueva en Gestion360Final con permisos de propietario y esquema dbo.', 1;
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped=0)
    THROW 50002, N'La base ya contiene tablas. No se ha modificado.', 1;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRY
BEGIN TRANSACTION;
EXEC sys.sp_executesql N'CREATE TABLE [AjusteInventario] (
    [Id] uniqueidentifier NOT NULL,
    [MateriaPrimaId] uniqueidentifier NULL,
    [ProductoId] uniqueidentifier NULL,
    [Aumentar] bit NOT NULL,
    [Cantidad] decimal(18,2) NOT NULL,
    [Motivo] nvarchar(32) NOT NULL,
    [Observacion] nvarchar(240) NULL,
    [Fecha] datetime2 NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_AjusteInventario] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_AjusteInventario_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_AjusteInventario_Articulo] CHECK (([ProductoId] IS NOT NULL AND [MateriaPrimaId] IS NULL) OR
([ProductoId] IS NULL AND [MateriaPrimaId] IS NOT NULL)),
    CONSTRAINT [CK_AjusteInventario_Cantidad] CHECK ([Cantidad] > 0)
);';
EXEC sys.sp_executesql N'CREATE TABLE [Archivo] (
    [Id] uniqueidentifier NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [NombreOriginal] nvarchar(240) NOT NULL,
    [ContentType] nvarchar(240) NOT NULL,
    [Clave] nvarchar(500) NOT NULL,
    [Bytes] bigint NOT NULL,
    [Ancho] int NULL,
    [Alto] int NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Archivo] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Archivo_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Archivo_Tamano] CHECK ([Bytes] > 0)
);';
EXEC sys.sp_executesql N'CREATE TABLE [Usuario] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Correo] nvarchar(254) NOT NULL,
    [PasswordHash] nvarchar(512) NOT NULL,
    [Rol] nvarchar(32) NOT NULL,
    [Telefono] nvarchar(240) NULL,
    [IntentosFallidos] int NOT NULL,
    [BloqueadoHasta] datetime2 NULL,
    [AvatarId] uniqueidentifier NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Usuario] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Usuario_Archivo_Id_AvatarId] FOREIGN KEY ([Id], [AvatarId]) REFERENCES [Archivo] ([UserId], [Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Categoria] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Descripcion] nvarchar(240) NULL,
    [Color] nvarchar(240) NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Categoria] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Categoria_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [FK_Categoria_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [CategoriaFinanciera] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_CategoriaFinanciera] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_CategoriaFinanciera_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [FK_CategoriaFinanciera_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [CategoriaPersonal] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Icono] nvarchar(240) NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_CategoriaPersonal] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_CategoriaPersonal_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [FK_CategoriaPersonal_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Cliente] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Telefono] nvarchar(240) NULL,
    [Correo] nvarchar(240) NULL,
    [Distrito] nvarchar(240) NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Cliente] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Cliente_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [FK_Cliente_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [CodigoRecuperacion] (
    [Id] uniqueidentifier NOT NULL,
    [CodigoHash] nvarchar(240) NOT NULL,
    [ExpiraEn] datetime2 NOT NULL,
    [VerificadoEn] datetime2 NULL,
    [TokenRestablecimientoHash] nvarchar(240) NULL,
    [UsadoEn] datetime2 NULL,
    [Intentos] int NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_CodigoRecuperacion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CodigoRecuperacion_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Cuenta] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Banco] nvarchar(240) NULL,
    [Referencia] nvarchar(240) NULL,
    [SaldoInicial] decimal(18,2) NOT NULL,
    [Saldo] decimal(18,2) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Cuenta] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Cuenta_UserId_Espacio_Id] UNIQUE ([UserId], [Espacio], [Id]),
    CONSTRAINT [AK_Cuenta_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Cuenta_Archivo] CHECK ([Estado] <> ''Archivado'' OR [Saldo] = 0),
    CONSTRAINT [CK_Cuenta_Saldo] CHECK ([Saldo] >= 0 AND [SaldoInicial] >= 0),
    CONSTRAINT [FK_Cuenta_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [MetaAhorro] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [HorizonteMeses] int NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [AhorroMensualObjetivo] decimal(18,2) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_MetaAhorro] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MetaAhorro_Objetivo] CHECK ([Monto] > 0 AND [HorizonteMeses] > 0 AND [AhorroMensualObjetivo] >= 0),
    CONSTRAINT [FK_MetaAhorro_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Negocio] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Ruc] nvarchar(11) NULL,
    [Rubro] nvarchar(240) NULL,
    [Telefono] nvarchar(240) NULL,
    [Direccion] nvarchar(240) NULL,
    [Correo] nvarchar(240) NULL,
    [Moneda] nvarchar(3) NOT NULL,
    [StockMinimoPorDefecto] int NOT NULL,
    [PreciosConIgv] bit NOT NULL,
    [Alertas] bit NOT NULL,
    [VentasAlCredito] bit NOT NULL,
    [LogoId] uniqueidentifier NULL,
    [PasoCompletado] int NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Negocio] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Negocio_Configuracion] CHECK ([StockMinimoPorDefecto] >= 0 AND [PasoCompletado] BETWEEN 0 AND 3 AND [Moneda] = ''PEN''),
    CONSTRAINT [CK_Negocio_Ruc] CHECK ([Ruc] IS NULL OR (LEN([Ruc]) = 11 AND [Ruc] NOT LIKE ''%[^0-9]%'')),
    CONSTRAINT [FK_Negocio_Archivo_UserId_LogoId] FOREIGN KEY ([UserId], [LogoId]) REFERENCES [Archivo] ([UserId], [Id]),
    CONSTRAINT [FK_Negocio_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Notificacion] (
    [Id] uniqueidentifier NOT NULL,
    [ClaveAviso] nvarchar(240) NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Titulo] nvarchar(240) NOT NULL,
    [Detalle] nvarchar(1500) NOT NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [Ruta] nvarchar(240) NOT NULL,
    [LeidaEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Notificacion] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Notificacion_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Preferencias] (
    [Id] uniqueidentifier NOT NULL,
    [EspacioInicial] nvarchar(32) NULL,
    [Idioma] nvarchar(240) NOT NULL,
    [ZonaHoraria] nvarchar(240) NOT NULL,
    [Notificaciones] bit NOT NULL,
    [Stock] bit NOT NULL,
    [Pedidos] bit NOT NULL,
    [Vencimientos] bit NOT NULL,
    [Presupuestos] bit NOT NULL,
    [Pagos] bit NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Preferencias] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Preferencias_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Proveedor] (
    [Id] uniqueidentifier NOT NULL,
    [RazonSocial] nvarchar(240) NOT NULL,
    [Ruc] nvarchar(11) NOT NULL,
    [Rubro] nvarchar(240) NULL,
    [Contacto] nvarchar(240) NULL,
    [Telefono] nvarchar(240) NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Proveedor] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Proveedor_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Proveedor_Ruc] CHECK (LEN([Ruc]) = 11 AND [Ruc] NOT LIKE ''%[^0-9]%''),
    CONSTRAINT [FK_Proveedor_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Recordatorio] (
    [Id] uniqueidentifier NOT NULL,
    [Titulo] nvarchar(240) NOT NULL,
    [Detalle] nvarchar(240) NULL,
    [Fecha] datetime2 NOT NULL,
    [Monto] decimal(18,2) NULL,
    [Frecuencia] nvarchar(32) NOT NULL,
    [Completado] bit NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Recordatorio] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Recordatorio_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [RefreshToken] (
    [Id] uniqueidentifier NOT NULL,
    [TokenHash] nvarchar(240) NOT NULL,
    [FamiliaId] uniqueidentifier NOT NULL,
    [ExpiraEn] datetime2 NOT NULL,
    [RevocadoEn] datetime2 NULL,
    [ReemplazadoPorId] uniqueidentifier NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_RefreshToken] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_RefreshToken_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [FK_RefreshToken_RefreshToken_UserId_ReemplazadoPorId] FOREIGN KEY ([UserId], [ReemplazadoPorId]) REFERENCES [RefreshToken] ([UserId], [Id]),
    CONSTRAINT [FK_RefreshToken_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [GastoHormiga] (
    [Id] uniqueidentifier NOT NULL,
    [Descripcion] nvarchar(240) NOT NULL,
    [CostoUnitario] decimal(18,2) NOT NULL,
    [VecesAlMes] int NOT NULL,
    [Anio] int NOT NULL,
    [Mes] int NOT NULL,
    [CategoriaPersonalId] uniqueidentifier NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_GastoHormiga] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_GastoHormiga_Periodo] CHECK ([Mes] BETWEEN 1 AND 12 AND [Anio] BETWEEN 1 AND 9999 AND [CostoUnitario] > 0 AND [VecesAlMes] > 0),
    CONSTRAINT [FK_GastoHormiga_CategoriaPersonal_UserId_CategoriaPersonalId] FOREIGN KEY ([UserId], [CategoriaPersonalId]) REFERENCES [CategoriaPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_GastoHormiga_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Presupuesto] (
    [Id] uniqueidentifier NOT NULL,
    [CategoriaPersonalId] uniqueidentifier NOT NULL,
    [Anio] int NOT NULL,
    [Mes] int NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Presupuesto] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Presupuesto_Periodo] CHECK ([Mes] BETWEEN 1 AND 12 AND [Anio] BETWEEN 1 AND 9999 AND [Monto] >= 0),
    CONSTRAINT [FK_Presupuesto_CategoriaPersonal_UserId_CategoriaPersonalId] FOREIGN KEY ([UserId], [CategoriaPersonalId]) REFERENCES [CategoriaPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_Presupuesto_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Pedido] (
    [Id] uniqueidentifier NOT NULL,
    [Numero] nvarchar(240) NOT NULL,
    [ClienteId] uniqueidentifier NOT NULL,
    [Canal] nvarchar(32) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [FechaEntrega] datetime2 NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [Anticipo] decimal(18,2) NOT NULL,
    [PreciosConIgv] bit NULL,
    [SaldoPendiente] decimal(18,2) NOT NULL,
    [Notas] nvarchar(240) NULL,
    [Situacion] nvarchar(32) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Pedido] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Pedido_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Pedido_Montos] CHECK ([Total] > 0 AND [Anticipo] BETWEEN 0 AND [Total] AND [SaldoPendiente] BETWEEN 0 AND [Total]),
    CONSTRAINT [FK_Pedido_Cliente_UserId_ClienteId] FOREIGN KEY ([UserId], [ClienteId]) REFERENCES [Cliente] ([UserId], [Id]),
    CONSTRAINT [FK_Pedido_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [CierreCaja] (
    [Id] uniqueidentifier NOT NULL,
    [CuentaId] uniqueidentifier NOT NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Esperado] decimal(18,2) NOT NULL,
    [Contado] decimal(18,2) NOT NULL,
    [Observacion] nvarchar(240) NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_CierreCaja] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_CierreCaja_Contado] CHECK ([Contado] >= 0),
    CONSTRAINT [CK_CierreCaja_Espacio] CHECK ([Espacio] = ''Negocio''),
    CONSTRAINT [FK_CierreCaja_Cuenta_UserId_Espacio_CuentaId] FOREIGN KEY ([UserId], [Espacio], [CuentaId]) REFERENCES [Cuenta] ([UserId], [Espacio], [Id]),
    CONSTRAINT [FK_CierreCaja_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [GastoPersonal] (
    [Id] uniqueidentifier NOT NULL,
    [Descripcion] nvarchar(240) NOT NULL,
    [CategoriaPersonalId] uniqueidentifier NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [Frecuencia] nvarchar(32) NOT NULL,
    [DiaPago] int NULL,
    [Fecha] datetime2 NOT NULL,
    [CuentaId] uniqueidentifier NOT NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [OrigenId] uniqueidentifier NULL,
    [ProximaEjecucion] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_GastoPersonal] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_GastoPersonal_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_GastoPersonal_Espacio] CHECK ([Espacio] = ''Personal''),
    CONSTRAINT [CK_GastoPersonal_Pago] CHECK ([Monto] > 0 AND ([DiaPago] IS NULL OR [DiaPago] BETWEEN 1 AND 31)),
    CONSTRAINT [FK_GastoPersonal_CategoriaPersonal_UserId_CategoriaPersonalId] FOREIGN KEY ([UserId], [CategoriaPersonalId]) REFERENCES [CategoriaPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_GastoPersonal_Cuenta_UserId_Espacio_CuentaId] FOREIGN KEY ([UserId], [Espacio], [CuentaId]) REFERENCES [Cuenta] ([UserId], [Espacio], [Id]),
    CONSTRAINT [FK_GastoPersonal_GastoPersonal_UserId_OrigenId] FOREIGN KEY ([UserId], [OrigenId]) REFERENCES [GastoPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_GastoPersonal_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [IngresoPersonal] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [Frecuencia] nvarchar(32) NOT NULL,
    [DiaCobro] int NULL,
    [Fecha] datetime2 NOT NULL,
    [CuentaId] uniqueidentifier NOT NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [CategoriaPersonalId] uniqueidentifier NULL,
    [OrigenId] uniqueidentifier NULL,
    [ProximaEjecucion] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_IngresoPersonal] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_IngresoPersonal_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_IngresoPersonal_Cobro] CHECK ([Monto] > 0 AND ([DiaCobro] IS NULL OR [DiaCobro] BETWEEN 1 AND 31)),
    CONSTRAINT [CK_IngresoPersonal_Espacio] CHECK ([Espacio] = ''Personal''),
    CONSTRAINT [FK_IngresoPersonal_CategoriaPersonal_UserId_CategoriaPersonalId] FOREIGN KEY ([UserId], [CategoriaPersonalId]) REFERENCES [CategoriaPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_IngresoPersonal_Cuenta_UserId_Espacio_CuentaId] FOREIGN KEY ([UserId], [Espacio], [CuentaId]) REFERENCES [Cuenta] ([UserId], [Espacio], [Id]),
    CONSTRAINT [FK_IngresoPersonal_IngresoPersonal_UserId_OrigenId] FOREIGN KEY ([UserId], [OrigenId]) REFERENCES [IngresoPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_IngresoPersonal_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Transferencia] (
    [Id] uniqueidentifier NOT NULL,
    [CuentaOrigenId] uniqueidentifier NOT NULL,
    [CuentaDestinoId] uniqueidentifier NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [Concepto] nvarchar(240) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [AnuladaEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Transferencia] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Transferencia_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Transferencia_Importe] CHECK ([Monto] > 0 AND [CuentaOrigenId] <> [CuentaDestinoId]),
    CONSTRAINT [FK_Transferencia_Cuenta_UserId_CuentaDestinoId] FOREIGN KEY ([UserId], [CuentaDestinoId]) REFERENCES [Cuenta] ([UserId], [Id]),
    CONSTRAINT [FK_Transferencia_Cuenta_UserId_CuentaOrigenId] FOREIGN KEY ([UserId], [CuentaOrigenId]) REFERENCES [Cuenta] ([UserId], [Id]),
    CONSTRAINT [FK_Transferencia_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Compra] (
    [Id] uniqueidentifier NOT NULL,
    [ProveedorId] uniqueidentifier NOT NULL,
    [NombreProveedor] nvarchar(240) NULL,
    [Comprobante] nvarchar(240) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Condicion] nvarchar(32) NOT NULL,
    [CuentaId] uniqueidentifier NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [Situacion] nvarchar(32) NOT NULL,
    [AdjuntoId] uniqueidentifier NULL,
    [AnuladaEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Compra] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Compra_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Compra_Espacio] CHECK ([Espacio] = ''Negocio''),
    CONSTRAINT [CK_Compra_Pago] CHECK ([Total] > 0 AND (([Condicion] = ''Contado'' AND [CuentaId] IS NOT NULL)
OR ([Condicion] <> ''Contado'' AND [CuentaId] IS NULL))),
    CONSTRAINT [FK_Compra_Archivo_UserId_AdjuntoId] FOREIGN KEY ([UserId], [AdjuntoId]) REFERENCES [Archivo] ([UserId], [Id]),
    CONSTRAINT [FK_Compra_Cuenta_UserId_Espacio_CuentaId] FOREIGN KEY ([UserId], [Espacio], [CuentaId]) REFERENCES [Cuenta] ([UserId], [Espacio], [Id]),
    CONSTRAINT [FK_Compra_Proveedor_UserId_ProveedorId] FOREIGN KEY ([UserId], [ProveedorId]) REFERENCES [Proveedor] ([UserId], [Id]),
    CONSTRAINT [FK_Compra_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [MateriaPrima] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [Unidad] nvarchar(32) NOT NULL,
    [Costo] decimal(18,2) NOT NULL,
    [StockInicial] decimal(18,2) NOT NULL,
    [Stock] decimal(18,2) NOT NULL,
    [StockMinimo] decimal(18,2) NOT NULL,
    [ProveedorId] uniqueidentifier NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_MateriaPrima] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_MateriaPrima_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_MateriaPrima_Stock] CHECK ([Stock] >= 0 AND [StockInicial] >= 0 AND [StockMinimo] >= 0 AND [Costo] >= 0),
    CONSTRAINT [FK_MateriaPrima_Proveedor_UserId_ProveedorId] FOREIGN KEY ([UserId], [ProveedorId]) REFERENCES [Proveedor] ([UserId], [Id]),
    CONSTRAINT [FK_MateriaPrima_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Producto] (
    [Id] uniqueidentifier NOT NULL,
    [Sku] nvarchar(64) NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [CategoriaId] uniqueidentifier NOT NULL,
    [ProveedorId] uniqueidentifier NULL,
    [Ubicacion] nvarchar(240) NULL,
    [Descripcion] nvarchar(2000) NULL,
    [Costo] decimal(18,2) NOT NULL,
    [Precio] decimal(18,2) NOT NULL,
    [StockInicial] int NOT NULL,
    [Stock] int NOT NULL,
    [StockMinimo] int NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Producto] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Producto_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Producto_Precios] CHECK ([Costo] >= 0 AND [Precio] > [Costo]),
    CONSTRAINT [CK_Producto_Stock] CHECK ([Stock] >= 0 AND [StockInicial] >= 0 AND [StockMinimo] >= 0),
    CONSTRAINT [FK_Producto_Categoria_UserId_CategoriaId] FOREIGN KEY ([UserId], [CategoriaId]) REFERENCES [Categoria] ([UserId], [Id]),
    CONSTRAINT [FK_Producto_Proveedor_UserId_ProveedorId] FOREIGN KEY ([UserId], [ProveedorId]) REFERENCES [Proveedor] ([UserId], [Id]),
    CONSTRAINT [FK_Producto_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [PedidoHistorialEstado] (
    [Id] uniqueidentifier NOT NULL,
    [PedidoId] uniqueidentifier NOT NULL,
    [Situacion] nvarchar(32) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Observacion] nvarchar(240) NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_PedidoHistorialEstado] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PedidoHistorialEstado_Pedido_UserId_PedidoId] FOREIGN KEY ([UserId], [PedidoId]) REFERENCES [Pedido] ([UserId], [Id]),
    CONSTRAINT [FK_PedidoHistorialEstado_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Venta] (
    [Id] uniqueidentifier NOT NULL,
    [Numero] nvarchar(240) NOT NULL,
    [ClienteId] uniqueidentifier NULL,
    [NombreCliente] nvarchar(240) NULL,
    [PreciosConIgv] bit NULL,
    [PedidoId] uniqueidentifier NULL,
    [Fecha] datetime2 NOT NULL,
    [Vencimiento] datetime2 NULL,
    [Subtotal] decimal(18,2) NOT NULL,
    [Descuento] decimal(18,2) NOT NULL,
    [BaseImponible] decimal(18,2) NOT NULL,
    [Igv] decimal(18,2) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [SaldoPendiente] decimal(18,2) NOT NULL,
    [Metodo] nvarchar(32) NOT NULL,
    [MontoRecibido] decimal(18,2) NOT NULL,
    [Vuelto] decimal(18,2) NOT NULL,
    [Situacion] nvarchar(32) NOT NULL,
    [AnuladaEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Venta] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Venta_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Venta_Montos] CHECK ([Subtotal] >= 0 AND [Descuento] BETWEEN 0 AND [Subtotal]
AND [SaldoPendiente] BETWEEN 0 AND [Total] AND [MontoRecibido] >= 0
AND [Vuelto] BETWEEN 0 AND [MontoRecibido] AND [Igv] >= 0 AND [BaseImponible] >= 0
AND ROUND([BaseImponible] + [Igv], 2) = [Total]),
    CONSTRAINT [FK_Venta_Cliente_UserId_ClienteId] FOREIGN KEY ([UserId], [ClienteId]) REFERENCES [Cliente] ([UserId], [Id]),
    CONSTRAINT [FK_Venta_Pedido_UserId_PedidoId] FOREIGN KEY ([UserId], [PedidoId]) REFERENCES [Pedido] ([UserId], [Id]),
    CONSTRAINT [FK_Venta_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [CuentaPorPagar] (
    [Id] uniqueidentifier NOT NULL,
    [CompraId] uniqueidentifier NOT NULL,
    [Vencimiento] datetime2 NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [SaldoPendiente] decimal(18,2) NOT NULL,
    [PagadaEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_CuentaPorPagar] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_CuentaPorPagar_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_CuentaPorPagar_Saldo] CHECK ([Total] > 0 AND [SaldoPendiente] BETWEEN 0 AND [Total]),
    CONSTRAINT [FK_CuentaPorPagar_Compra_UserId_CompraId] FOREIGN KEY ([UserId], [CompraId]) REFERENCES [Compra] ([UserId], [Id]),
    CONSTRAINT [FK_CuentaPorPagar_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [CompraDetalle] (
    [Id] uniqueidentifier NOT NULL,
    [CompraId] uniqueidentifier NOT NULL,
    [NombreArticulo] nvarchar(240) NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [ProductoId] uniqueidentifier NULL,
    [MateriaPrimaId] uniqueidentifier NULL,
    [Cantidad] decimal(18,2) NOT NULL,
    [CostoUnitario] decimal(18,2) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_CompraDetalle] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_CompraDetalle_Articulo] CHECK (([ProductoId] IS NOT NULL AND [MateriaPrimaId] IS NULL) OR
([ProductoId] IS NULL AND [MateriaPrimaId] IS NOT NULL)),
    CONSTRAINT [CK_CompraDetalle_Tipo] CHECK (([Tipo] = ''Producto'' AND [ProductoId] IS NOT NULL) OR ([Tipo] = ''MateriaPrima'' AND [MateriaPrimaId] IS NOT NULL)),
    CONSTRAINT [CK_CompraDetalle_Valores] CHECK ([Cantidad] > 0 AND [CostoUnitario] > 0 AND [Total] > 0),
    CONSTRAINT [FK_CompraDetalle_Compra_UserId_CompraId] FOREIGN KEY ([UserId], [CompraId]) REFERENCES [Compra] ([UserId], [Id]),
    CONSTRAINT [FK_CompraDetalle_MateriaPrima_UserId_MateriaPrimaId] FOREIGN KEY ([UserId], [MateriaPrimaId]) REFERENCES [MateriaPrima] ([UserId], [Id]),
    CONSTRAINT [FK_CompraDetalle_Producto_UserId_ProductoId] FOREIGN KEY ([UserId], [ProductoId]) REFERENCES [Producto] ([UserId], [Id]),
    CONSTRAINT [FK_CompraDetalle_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [PedidoDetalle] (
    [Id] uniqueidentifier NOT NULL,
    [PedidoId] uniqueidentifier NOT NULL,
    [ProductoId] uniqueidentifier NOT NULL,
    [Cantidad] int NOT NULL,
    [PrecioUnitario] decimal(18,2) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_PedidoDetalle] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_PedidoDetalle_Linea] CHECK ([Cantidad] > 0 AND [PrecioUnitario] > 0 AND [Total] > 0),
    CONSTRAINT [FK_PedidoDetalle_Pedido_UserId_PedidoId] FOREIGN KEY ([UserId], [PedidoId]) REFERENCES [Pedido] ([UserId], [Id]),
    CONSTRAINT [FK_PedidoDetalle_Producto_UserId_ProductoId] FOREIGN KEY ([UserId], [ProductoId]) REFERENCES [Producto] ([UserId], [Id]),
    CONSTRAINT [FK_PedidoDetalle_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [ProductoImagen] (
    [Id] uniqueidentifier NOT NULL,
    [ProductoId] uniqueidentifier NOT NULL,
    [OriginalId] uniqueidentifier NOT NULL,
    [MedianaId] uniqueidentifier NOT NULL,
    [MiniaturaId] uniqueidentifier NOT NULL,
    [Principal] bit NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_ProductoImagen] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProductoImagen_Archivo_UserId_MedianaId] FOREIGN KEY ([UserId], [MedianaId]) REFERENCES [Archivo] ([UserId], [Id]),
    CONSTRAINT [FK_ProductoImagen_Archivo_UserId_MiniaturaId] FOREIGN KEY ([UserId], [MiniaturaId]) REFERENCES [Archivo] ([UserId], [Id]),
    CONSTRAINT [FK_ProductoImagen_Archivo_UserId_OriginalId] FOREIGN KEY ([UserId], [OriginalId]) REFERENCES [Archivo] ([UserId], [Id]),
    CONSTRAINT [FK_ProductoImagen_Producto_UserId_ProductoId] FOREIGN KEY ([UserId], [ProductoId]) REFERENCES [Producto] ([UserId], [Id]),
    CONSTRAINT [FK_ProductoImagen_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Receta] (
    [Id] uniqueidentifier NOT NULL,
    [Nombre] nvarchar(240) NOT NULL,
    [ProductoId] uniqueidentifier NOT NULL,
    [Rendimiento] int NOT NULL,
    [ManoObra] decimal(18,2) NOT NULL,
    [CostosIndirectos] decimal(18,2) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Receta] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Receta_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Receta_Costeo] CHECK ([Rendimiento] > 0 AND [ManoObra] >= 0 AND [CostosIndirectos] >= 0),
    CONSTRAINT [FK_Receta_Producto_UserId_ProductoId] FOREIGN KEY ([UserId], [ProductoId]) REFERENCES [Producto] ([UserId], [Id]),
    CONSTRAINT [FK_Receta_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Cobro] (
    [Id] uniqueidentifier NOT NULL,
    [VentaId] uniqueidentifier NULL,
    [PedidoId] uniqueidentifier NULL,
    [CuentaId] uniqueidentifier NOT NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [Metodo] nvarchar(32) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [EsAnticipo] bit NOT NULL,
    [AnuladoEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Cobro] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Cobro_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Cobro_Documento] CHECK ([Monto] > 0 AND (([VentaId] IS NOT NULL AND [PedidoId] IS NULL AND [EsAnticipo] = 0)
    OR ([VentaId] IS NULL AND [PedidoId] IS NOT NULL))),
    CONSTRAINT [CK_Cobro_Espacio] CHECK ([Espacio] = ''Negocio''),
    CONSTRAINT [FK_Cobro_Cuenta_UserId_Espacio_CuentaId] FOREIGN KEY ([UserId], [Espacio], [CuentaId]) REFERENCES [Cuenta] ([UserId], [Espacio], [Id]),
    CONSTRAINT [FK_Cobro_Pedido_UserId_PedidoId] FOREIGN KEY ([UserId], [PedidoId]) REFERENCES [Pedido] ([UserId], [Id]),
    CONSTRAINT [FK_Cobro_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id]),
    CONSTRAINT [FK_Cobro_Venta_UserId_VentaId] FOREIGN KEY ([UserId], [VentaId]) REFERENCES [Venta] ([UserId], [Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [VentaDetalle] (
    [Id] uniqueidentifier NOT NULL,
    [VentaId] uniqueidentifier NOT NULL,
    [ProductoId] uniqueidentifier NOT NULL,
    [Cantidad] int NOT NULL,
    [PrecioUnitario] decimal(18,2) NOT NULL,
    [NombreProducto] nvarchar(240) NULL,
    [CostoUnitario] decimal(18,2) NOT NULL,
    [Descuento] decimal(18,2) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_VentaDetalle] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_VentaDetalle_UserId_VentaId_ProductoId] UNIQUE ([UserId], [VentaId], [ProductoId]),
    CONSTRAINT [CK_VentaDetalle_Linea] CHECK ([Cantidad] > 0 AND [CostoUnitario] >= 0 AND [PrecioUnitario] > 0 AND [Descuento] >= 0 AND [Total] >= 0),
    CONSTRAINT [FK_VentaDetalle_Producto_UserId_ProductoId] FOREIGN KEY ([UserId], [ProductoId]) REFERENCES [Producto] ([UserId], [Id]),
    CONSTRAINT [FK_VentaDetalle_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id]),
    CONSTRAINT [FK_VentaDetalle_Venta_UserId_VentaId] FOREIGN KEY ([UserId], [VentaId]) REFERENCES [Venta] ([UserId], [Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [PagoProveedor] (
    [Id] uniqueidentifier NOT NULL,
    [CuentaPorPagarId] uniqueidentifier NOT NULL,
    [CuentaId] uniqueidentifier NOT NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [AnuladoEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_PagoProveedor] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_PagoProveedor_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_PagoProveedor_Espacio] CHECK ([Espacio] = ''Negocio''),
    CONSTRAINT [CK_PagoProveedor_Monto] CHECK ([Monto] > 0),
    CONSTRAINT [FK_PagoProveedor_CuentaPorPagar_UserId_CuentaPorPagarId] FOREIGN KEY ([UserId], [CuentaPorPagarId]) REFERENCES [CuentaPorPagar] ([UserId], [Id]),
    CONSTRAINT [FK_PagoProveedor_Cuenta_UserId_Espacio_CuentaId] FOREIGN KEY ([UserId], [Espacio], [CuentaId]) REFERENCES [Cuenta] ([UserId], [Espacio], [Id]),
    CONSTRAINT [FK_PagoProveedor_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [LoteProduccion] (
    [Id] uniqueidentifier NOT NULL,
    [RecetaId] uniqueidentifier NOT NULL,
    [ProductoId] uniqueidentifier NULL,
    [NombreReceta] nvarchar(240) NULL,
    [NombreProducto] nvarchar(240) NULL,
    [CostoMateriales] decimal(18,2) NULL,
    [ManoObra] decimal(18,2) NULL,
    [CostosIndirectos] decimal(18,2) NULL,
    [NumeroLotes] int NOT NULL,
    [UnidadesPlanificadas] int NOT NULL,
    [UnidadesObtenidas] int NOT NULL,
    [Desperdicio] int NOT NULL,
    [Motivo] nvarchar(240) NULL,
    [Responsable] nvarchar(240) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [CostoTotal] decimal(18,2) NOT NULL,
    [Situacion] nvarchar(32) NOT NULL,
    [TerminadoEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_LoteProduccion] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_LoteProduccion_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_LoteProduccion_Unidades] CHECK ([NumeroLotes] > 0 AND [UnidadesPlanificadas] > 0 AND [UnidadesObtenidas] >= 0
AND [Desperdicio] >= 0 AND [CostoTotal] >= 0),
    CONSTRAINT [FK_LoteProduccion_Producto_UserId_ProductoId] FOREIGN KEY ([UserId], [ProductoId]) REFERENCES [Producto] ([UserId], [Id]),
    CONSTRAINT [FK_LoteProduccion_Receta_UserId_RecetaId] FOREIGN KEY ([UserId], [RecetaId]) REFERENCES [Receta] ([UserId], [Id]),
    CONSTRAINT [FK_LoteProduccion_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [RecetaInsumo] (
    [Id] uniqueidentifier NOT NULL,
    [RecetaId] uniqueidentifier NOT NULL,
    [MateriaPrimaId] uniqueidentifier NOT NULL,
    [Cantidad] decimal(18,2) NOT NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_RecetaInsumo] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_RecetaInsumo_Cantidad] CHECK ([Cantidad] > 0),
    CONSTRAINT [FK_RecetaInsumo_MateriaPrima_UserId_MateriaPrimaId] FOREIGN KEY ([UserId], [MateriaPrimaId]) REFERENCES [MateriaPrima] ([UserId], [Id]),
    CONSTRAINT [FK_RecetaInsumo_Receta_UserId_RecetaId] FOREIGN KEY ([UserId], [RecetaId]) REFERENCES [Receta] ([UserId], [Id]),
    CONSTRAINT [FK_RecetaInsumo_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [Devolucion] (
    [Id] uniqueidentifier NOT NULL,
    [VentaId] uniqueidentifier NULL,
    [ProductoId] uniqueidentifier NULL,
    [PedidoId] uniqueidentifier NULL,
    [Cantidad] int NOT NULL,
    [Monto] decimal(18,2) NOT NULL,
    [Motivo] nvarchar(240) NOT NULL,
    [CreditoAplicado] decimal(18,2) NOT NULL,
    [Solucion] nvarchar(32) NOT NULL,
    [ReingresarStock] bit NOT NULL,
    [Situacion] nvarchar(32) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [ResueltaEn] datetime2 NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Devolucion] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Devolucion_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_Devolucion_Credito] CHECK ([CreditoAplicado] BETWEEN 0 AND [Monto]),
    CONSTRAINT [CK_Devolucion_Documento] CHECK ([Monto] >= 0 AND (
([VentaId] IS NOT NULL AND [ProductoId] IS NOT NULL AND [PedidoId] IS NULL AND [Cantidad] > 0)
OR ([PedidoId] IS NOT NULL AND [VentaId] IS NULL AND [ProductoId] IS NULL AND [Cantidad] = 0 AND [ReingresarStock] = 0))),
    CONSTRAINT [FK_Devolucion_Pedido_UserId_PedidoId] FOREIGN KEY ([UserId], [PedidoId]) REFERENCES [Pedido] ([UserId], [Id]),
    CONSTRAINT [FK_Devolucion_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id]),
    CONSTRAINT [FK_Devolucion_VentaDetalle_UserId_VentaId_ProductoId] FOREIGN KEY ([UserId], [VentaId], [ProductoId]) REFERENCES [VentaDetalle] ([UserId], [VentaId], [ProductoId])
);';
EXEC sys.sp_executesql N'CREATE TABLE [MovimientoFinanciero] (
    [Id] uniqueidentifier NOT NULL,
    [CuentaId] uniqueidentifier NOT NULL,
    [Espacio] nvarchar(32) NOT NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Origen] nvarchar(32) NOT NULL,
    [CategoriaFinancieraId] uniqueidentifier NULL,
    [CategoriaPersonalId] uniqueidentifier NULL,
    [Monto] decimal(18,2) NOT NULL,
    [Descripcion] nvarchar(240) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [SaldoResultante] decimal(18,2) NOT NULL,
    [ComprobanteId] uniqueidentifier NULL,
    [Recurrente] bit NOT NULL,
    [ProximaEjecucion] datetime2 NULL,
    [AnuladoEn] datetime2 NULL,
    [MovimientoOrigenId] uniqueidentifier NULL,
    [CobroId] uniqueidentifier NULL,
    [CompraId] uniqueidentifier NULL,
    [PagoProveedorId] uniqueidentifier NULL,
    [DevolucionId] uniqueidentifier NULL,
    [TransferenciaId] uniqueidentifier NULL,
    [IngresoPersonalId] uniqueidentifier NULL,
    [GastoPersonalId] uniqueidentifier NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_MovimientoFinanciero] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_MovimientoFinanciero_UserId_Id] UNIQUE ([UserId], [Id]),
    CONSTRAINT [CK_MovimientoFinanciero_Monto] CHECK ([Monto] > 0 AND [SaldoResultante] >= 0),
    CONSTRAINT [CK_MovimientoFinanciero_Origen] CHECK (([Espacio] = ''Negocio'' AND [CategoriaPersonalId] IS NULL AND [IngresoPersonalId] IS NULL AND [GastoPersonalId] IS NULL)
OR ([Espacio] = ''Personal'' AND [CategoriaFinancieraId] IS NULL AND [CobroId] IS NULL
    AND [CompraId] IS NULL AND [PagoProveedorId] IS NULL AND [DevolucionId] IS NULL)),
    CONSTRAINT [FK_MovimientoFinanciero_Archivo_UserId_ComprobanteId] FOREIGN KEY ([UserId], [ComprobanteId]) REFERENCES [Archivo] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_CategoriaFinanciera_UserId_CategoriaFinancieraId] FOREIGN KEY ([UserId], [CategoriaFinancieraId]) REFERENCES [CategoriaFinanciera] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_CategoriaPersonal_UserId_CategoriaPersonalId] FOREIGN KEY ([UserId], [CategoriaPersonalId]) REFERENCES [CategoriaPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_Cobro_UserId_CobroId] FOREIGN KEY ([UserId], [CobroId]) REFERENCES [Cobro] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_Compra_UserId_CompraId] FOREIGN KEY ([UserId], [CompraId]) REFERENCES [Compra] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_Cuenta_UserId_Espacio_CuentaId] FOREIGN KEY ([UserId], [Espacio], [CuentaId]) REFERENCES [Cuenta] ([UserId], [Espacio], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_Devolucion_UserId_DevolucionId] FOREIGN KEY ([UserId], [DevolucionId]) REFERENCES [Devolucion] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_GastoPersonal_UserId_GastoPersonalId] FOREIGN KEY ([UserId], [GastoPersonalId]) REFERENCES [GastoPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_IngresoPersonal_UserId_IngresoPersonalId] FOREIGN KEY ([UserId], [IngresoPersonalId]) REFERENCES [IngresoPersonal] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_MovimientoFinanciero_UserId_MovimientoOrigenId] FOREIGN KEY ([UserId], [MovimientoOrigenId]) REFERENCES [MovimientoFinanciero] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_PagoProveedor_UserId_PagoProveedorId] FOREIGN KEY ([UserId], [PagoProveedorId]) REFERENCES [PagoProveedor] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_Transferencia_UserId_TransferenciaId] FOREIGN KEY ([UserId], [TransferenciaId]) REFERENCES [Transferencia] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoFinanciero_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id])
);';
EXEC sys.sp_executesql N'CREATE TABLE [MovimientoInventario] (
    [Id] uniqueidentifier NOT NULL,
    [ProductoId] uniqueidentifier NULL,
    [MateriaPrimaId] uniqueidentifier NULL,
    [Tipo] nvarchar(32) NOT NULL,
    [Fecha] datetime2 NOT NULL,
    [Cantidad] decimal(18,2) NOT NULL,
    [StockResultante] decimal(18,2) NOT NULL,
    [CostoUnitario] decimal(18,2) NOT NULL,
    [CompraId] uniqueidentifier NULL,
    [VentaId] uniqueidentifier NULL,
    [LoteId] uniqueidentifier NULL,
    [AjusteId] uniqueidentifier NULL,
    [DevolucionId] uniqueidentifier NULL,
    [Estado] nvarchar(32) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] uniqueidentifier NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] uniqueidentifier NOT NULL,
    [RowVersion] rowversion NOT NULL,
    [UserId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_MovimientoInventario] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_MovimientoInventario_Articulo] CHECK (([ProductoId] IS NOT NULL AND [MateriaPrimaId] IS NULL) OR
([ProductoId] IS NULL AND [MateriaPrimaId] IS NOT NULL)),
    CONSTRAINT [CK_MovimientoInventario_Origen] CHECK ((CASE WHEN [VentaId] IS NULL THEN 0 ELSE 1 END +
 CASE WHEN [CompraId] IS NULL THEN 0 ELSE 1 END +
 CASE WHEN [LoteId] IS NULL THEN 0 ELSE 1 END +
 CASE WHEN [AjusteId] IS NULL THEN 0 ELSE 1 END +
 CASE WHEN [DevolucionId] IS NULL THEN 0 ELSE 1 END) = 1),
    CONSTRAINT [CK_MovimientoInventario_Valores] CHECK ([Cantidad] <> 0 AND [StockResultante] >= 0 AND [CostoUnitario] >= 0),
    CONSTRAINT [FK_MovimientoInventario_AjusteInventario_UserId_AjusteId] FOREIGN KEY ([UserId], [AjusteId]) REFERENCES [AjusteInventario] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoInventario_Compra_UserId_CompraId] FOREIGN KEY ([UserId], [CompraId]) REFERENCES [Compra] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoInventario_Devolucion_UserId_DevolucionId] FOREIGN KEY ([UserId], [DevolucionId]) REFERENCES [Devolucion] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoInventario_LoteProduccion_UserId_LoteId] FOREIGN KEY ([UserId], [LoteId]) REFERENCES [LoteProduccion] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoInventario_MateriaPrima_UserId_MateriaPrimaId] FOREIGN KEY ([UserId], [MateriaPrimaId]) REFERENCES [MateriaPrima] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoInventario_Producto_UserId_ProductoId] FOREIGN KEY ([UserId], [ProductoId]) REFERENCES [Producto] ([UserId], [Id]),
    CONSTRAINT [FK_MovimientoInventario_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id]),
    CONSTRAINT [FK_MovimientoInventario_Venta_UserId_VentaId] FOREIGN KEY ([UserId], [VentaId]) REFERENCES [Venta] ([UserId], [Id])
);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_AjusteInventario_UserId_Estado] ON [AjusteInventario] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_AjusteInventario_UserId_Fecha] ON [AjusteInventario] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_AjusteInventario_UserId_MateriaPrimaId] ON [AjusteInventario] ([UserId], [MateriaPrimaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_AjusteInventario_UserId_ProductoId] ON [AjusteInventario] ([UserId], [ProductoId]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Archivo_UserId_Clave] ON [Archivo] ([UserId], [Clave]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Archivo_UserId_Estado] ON [Archivo] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Categoria_UserId_Estado] ON [Categoria] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Categoria_UserId_Nombre] ON [Categoria] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CategoriaFinanciera_UserId_Estado] ON [CategoriaFinanciera] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CategoriaFinanciera_UserId_Nombre] ON [CategoriaFinanciera] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_CategoriaFinanciera_UserId_Tipo_Nombre] ON [CategoriaFinanciera] ([UserId], [Tipo], [Nombre]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CategoriaPersonal_UserId_Estado] ON [CategoriaPersonal] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CategoriaPersonal_UserId_Nombre] ON [CategoriaPersonal] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_CategoriaPersonal_UserId_Tipo_Nombre] ON [CategoriaPersonal] ([UserId], [Tipo], [Nombre]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CierreCaja_UserId_CuentaId_Fecha] ON [CierreCaja] ([UserId], [CuentaId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CierreCaja_UserId_Espacio_CuentaId] ON [CierreCaja] ([UserId], [Espacio], [CuentaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CierreCaja_UserId_Estado] ON [CierreCaja] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CierreCaja_UserId_Fecha] ON [CierreCaja] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cliente_UserId_Estado] ON [Cliente] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cliente_UserId_Nombre] ON [Cliente] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cobro_UserId_Espacio_CuentaId] ON [Cobro] ([UserId], [Espacio], [CuentaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cobro_UserId_Estado] ON [Cobro] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cobro_UserId_Fecha] ON [Cobro] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cobro_UserId_PedidoId] ON [Cobro] ([UserId], [PedidoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cobro_UserId_VentaId] ON [Cobro] ([UserId], [VentaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CodigoRecuperacion_UserId_Estado] ON [CodigoRecuperacion] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CodigoRecuperacion_UserId_ExpiraEn] ON [CodigoRecuperacion] ([UserId], [ExpiraEn]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Compra_UserId_AdjuntoId] ON [Compra] ([UserId], [AdjuntoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Compra_UserId_Espacio_CuentaId] ON [Compra] ([UserId], [Espacio], [CuentaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Compra_UserId_Estado] ON [Compra] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Compra_UserId_Fecha] ON [Compra] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Compra_UserId_ProveedorId_Comprobante] ON [Compra] ([UserId], [ProveedorId], [Comprobante]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Compra_UserId_Situacion_Fecha] ON [Compra] ([UserId], [Situacion], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CompraDetalle_UserId_CompraId] ON [CompraDetalle] ([UserId], [CompraId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CompraDetalle_UserId_Estado] ON [CompraDetalle] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CompraDetalle_UserId_MateriaPrimaId] ON [CompraDetalle] ([UserId], [MateriaPrimaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CompraDetalle_UserId_ProductoId] ON [CompraDetalle] ([UserId], [ProductoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cuenta_UserId_Espacio_Estado] ON [Cuenta] ([UserId], [Espacio], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cuenta_UserId_Estado] ON [Cuenta] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Cuenta_UserId_Nombre] ON [Cuenta] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_CuentaPorPagar_UserId_CompraId] ON [CuentaPorPagar] ([UserId], [CompraId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CuentaPorPagar_UserId_Estado] ON [CuentaPorPagar] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_CuentaPorPagar_UserId_Vencimiento] ON [CuentaPorPagar] ([UserId], [Vencimiento]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Devolucion_UserId_Estado] ON [Devolucion] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Devolucion_UserId_Fecha] ON [Devolucion] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Devolucion_UserId_PedidoId] ON [Devolucion] ([UserId], [PedidoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Devolucion_UserId_VentaId_ProductoId] ON [Devolucion] ([UserId], [VentaId], [ProductoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_GastoHormiga_UserId_Anio_Mes] ON [GastoHormiga] ([UserId], [Anio], [Mes]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_GastoHormiga_UserId_CategoriaPersonalId] ON [GastoHormiga] ([UserId], [CategoriaPersonalId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_GastoHormiga_UserId_Estado] ON [GastoHormiga] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_GastoPersonal_UserId_CategoriaPersonalId_Fecha] ON [GastoPersonal] ([UserId], [CategoriaPersonalId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_GastoPersonal_UserId_Espacio_CuentaId] ON [GastoPersonal] ([UserId], [Espacio], [CuentaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_GastoPersonal_UserId_Estado] ON [GastoPersonal] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_GastoPersonal_UserId_Fecha] ON [GastoPersonal] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_GastoPersonal_UserId_OrigenId_Fecha] ON [GastoPersonal] ([UserId], [OrigenId], [Fecha]) WHERE [OrigenId] IS NOT NULL;';
EXEC sys.sp_executesql N'CREATE INDEX [IX_GastoPersonal_UserId_ProximaEjecucion] ON [GastoPersonal] ([UserId], [ProximaEjecucion]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_IngresoPersonal_UserId_CategoriaPersonalId] ON [IngresoPersonal] ([UserId], [CategoriaPersonalId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_IngresoPersonal_UserId_CuentaId_Fecha] ON [IngresoPersonal] ([UserId], [CuentaId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_IngresoPersonal_UserId_Espacio_CuentaId] ON [IngresoPersonal] ([UserId], [Espacio], [CuentaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_IngresoPersonal_UserId_Estado] ON [IngresoPersonal] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_IngresoPersonal_UserId_Fecha] ON [IngresoPersonal] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_IngresoPersonal_UserId_Nombre] ON [IngresoPersonal] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_IngresoPersonal_UserId_OrigenId_Fecha] ON [IngresoPersonal] ([UserId], [OrigenId], [Fecha]) WHERE [OrigenId] IS NOT NULL;';
EXEC sys.sp_executesql N'CREATE INDEX [IX_IngresoPersonal_UserId_ProximaEjecucion] ON [IngresoPersonal] ([UserId], [ProximaEjecucion]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_LoteProduccion_UserId_Estado] ON [LoteProduccion] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_LoteProduccion_UserId_Fecha] ON [LoteProduccion] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_LoteProduccion_UserId_ProductoId] ON [LoteProduccion] ([UserId], [ProductoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_LoteProduccion_UserId_RecetaId] ON [LoteProduccion] ([UserId], [RecetaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_LoteProduccion_UserId_Situacion_Fecha] ON [LoteProduccion] ([UserId], [Situacion], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MateriaPrima_UserId_Estado] ON [MateriaPrima] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MateriaPrima_UserId_Nombre] ON [MateriaPrima] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MateriaPrima_UserId_ProveedorId] ON [MateriaPrima] ([UserId], [ProveedorId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MetaAhorro_UserId_Estado] ON [MetaAhorro] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MetaAhorro_UserId_Fecha] ON [MetaAhorro] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MetaAhorro_UserId_Nombre] ON [MetaAhorro] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_CategoriaFinancieraId] ON [MovimientoFinanciero] ([UserId], [CategoriaFinancieraId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_CategoriaPersonalId] ON [MovimientoFinanciero] ([UserId], [CategoriaPersonalId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_CobroId] ON [MovimientoFinanciero] ([UserId], [CobroId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_CompraId] ON [MovimientoFinanciero] ([UserId], [CompraId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_ComprobanteId] ON [MovimientoFinanciero] ([UserId], [ComprobanteId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_CuentaId_Fecha] ON [MovimientoFinanciero] ([UserId], [CuentaId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_DevolucionId] ON [MovimientoFinanciero] ([UserId], [DevolucionId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_Espacio_CuentaId] ON [MovimientoFinanciero] ([UserId], [Espacio], [CuentaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_Espacio_Fecha] ON [MovimientoFinanciero] ([UserId], [Espacio], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_Estado] ON [MovimientoFinanciero] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_Fecha] ON [MovimientoFinanciero] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_MovimientoFinanciero_UserId_GastoPersonalId] ON [MovimientoFinanciero] ([UserId], [GastoPersonalId]) WHERE [GastoPersonalId] IS NOT NULL AND [AnuladoEn] IS NULL;';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_MovimientoFinanciero_UserId_IngresoPersonalId] ON [MovimientoFinanciero] ([UserId], [IngresoPersonalId]) WHERE [IngresoPersonalId] IS NOT NULL AND [AnuladoEn] IS NULL;';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_MovimientoFinanciero_UserId_MovimientoOrigenId_Fecha] ON [MovimientoFinanciero] ([UserId], [MovimientoOrigenId], [Fecha]) WHERE [Origen] = ''Recurrente'' AND [MovimientoOrigenId] IS NOT NULL;';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_MovimientoFinanciero_UserId_MovimientoOrigenId_Origen] ON [MovimientoFinanciero] ([UserId], [MovimientoOrigenId], [Origen]) WHERE [Origen] = ''Anulacion'' AND [MovimientoOrigenId] IS NOT NULL;';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_PagoProveedorId] ON [MovimientoFinanciero] ([UserId], [PagoProveedorId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoFinanciero_UserId_ProximaEjecucion] ON [MovimientoFinanciero] ([UserId], [ProximaEjecucion]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_MovimientoFinanciero_UserId_TransferenciaId_Tipo] ON [MovimientoFinanciero] ([UserId], [TransferenciaId], [Tipo]) WHERE [TransferenciaId] IS NOT NULL;';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_AjusteId] ON [MovimientoInventario] ([UserId], [AjusteId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_CompraId] ON [MovimientoInventario] ([UserId], [CompraId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_DevolucionId] ON [MovimientoInventario] ([UserId], [DevolucionId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_Estado] ON [MovimientoInventario] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_Fecha] ON [MovimientoInventario] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_LoteId] ON [MovimientoInventario] ([UserId], [LoteId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_MateriaPrimaId] ON [MovimientoInventario] ([UserId], [MateriaPrimaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_ProductoId_Fecha] ON [MovimientoInventario] ([UserId], [ProductoId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_MovimientoInventario_UserId_VentaId] ON [MovimientoInventario] ([UserId], [VentaId]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Negocio_UserId] ON [Negocio] ([UserId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Negocio_UserId_Estado] ON [Negocio] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Negocio_UserId_LogoId] ON [Negocio] ([UserId], [LogoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Negocio_UserId_Nombre] ON [Negocio] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Notificacion_UserId_ClaveAviso] ON [Notificacion] ([UserId], [ClaveAviso]) WHERE [ClaveAviso] IS NOT NULL;';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Notificacion_UserId_Espacio_LeidaEn_CreatedAt] ON [Notificacion] ([UserId], [Espacio], [LeidaEn], [CreatedAt]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Notificacion_UserId_Estado] ON [Notificacion] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PagoProveedor_UserId_CuentaPorPagarId] ON [PagoProveedor] ([UserId], [CuentaPorPagarId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PagoProveedor_UserId_Espacio_CuentaId] ON [PagoProveedor] ([UserId], [Espacio], [CuentaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PagoProveedor_UserId_Estado] ON [PagoProveedor] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PagoProveedor_UserId_Fecha] ON [PagoProveedor] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Pedido_UserId_ClienteId] ON [Pedido] ([UserId], [ClienteId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Pedido_UserId_Estado] ON [Pedido] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Pedido_UserId_Fecha] ON [Pedido] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Pedido_UserId_Numero] ON [Pedido] ([UserId], [Numero]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Pedido_UserId_Situacion_FechaEntrega] ON [Pedido] ([UserId], [Situacion], [FechaEntrega]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PedidoDetalle_UserId_Estado] ON [PedidoDetalle] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PedidoDetalle_UserId_PedidoId] ON [PedidoDetalle] ([UserId], [PedidoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PedidoDetalle_UserId_ProductoId] ON [PedidoDetalle] ([UserId], [ProductoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PedidoHistorialEstado_UserId_Estado] ON [PedidoHistorialEstado] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PedidoHistorialEstado_UserId_Fecha] ON [PedidoHistorialEstado] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_PedidoHistorialEstado_UserId_PedidoId] ON [PedidoHistorialEstado] ([UserId], [PedidoId]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Preferencias_UserId] ON [Preferencias] ([UserId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Preferencias_UserId_Estado] ON [Preferencias] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Presupuesto_UserId_Anio_Mes_CategoriaPersonalId] ON [Presupuesto] ([UserId], [Anio], [Mes], [CategoriaPersonalId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Presupuesto_UserId_CategoriaPersonalId] ON [Presupuesto] ([UserId], [CategoriaPersonalId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Presupuesto_UserId_Estado] ON [Presupuesto] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Producto_UserId_CategoriaId] ON [Producto] ([UserId], [CategoriaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Producto_UserId_Estado] ON [Producto] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Producto_UserId_Nombre] ON [Producto] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Producto_UserId_ProveedorId] ON [Producto] ([UserId], [ProveedorId]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Producto_UserId_Sku] ON [Producto] ([UserId], [Sku]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_ProductoImagen_UserId_Estado] ON [ProductoImagen] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_ProductoImagen_UserId_MedianaId] ON [ProductoImagen] ([UserId], [MedianaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_ProductoImagen_UserId_MiniaturaId] ON [ProductoImagen] ([UserId], [MiniaturaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_ProductoImagen_UserId_OriginalId] ON [ProductoImagen] ([UserId], [OriginalId]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_ProductoImagen_UserId_ProductoId] ON [ProductoImagen] ([UserId], [ProductoId]) WHERE [Principal] = 1 AND [Estado] = ''Activo'';';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Proveedor_UserId_Estado] ON [Proveedor] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Proveedor_UserId_RazonSocial] ON [Proveedor] ([UserId], [RazonSocial]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Proveedor_UserId_Ruc] ON [Proveedor] ([UserId], [Ruc]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Receta_UserId_Estado] ON [Receta] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Receta_UserId_Nombre] ON [Receta] ([UserId], [Nombre]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Receta_UserId_ProductoId] ON [Receta] ([UserId], [ProductoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_RecetaInsumo_UserId_Estado] ON [RecetaInsumo] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_RecetaInsumo_UserId_MateriaPrimaId] ON [RecetaInsumo] ([UserId], [MateriaPrimaId]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_RecetaInsumo_UserId_RecetaId_MateriaPrimaId] ON [RecetaInsumo] ([UserId], [RecetaId], [MateriaPrimaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Recordatorio_UserId_Estado] ON [Recordatorio] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Recordatorio_UserId_Fecha] ON [Recordatorio] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_RefreshToken_TokenHash] ON [RefreshToken] ([TokenHash]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_RefreshToken_UserId_Estado] ON [RefreshToken] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_RefreshToken_UserId_FamiliaId] ON [RefreshToken] ([UserId], [FamiliaId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_RefreshToken_UserId_ReemplazadoPorId] ON [RefreshToken] ([UserId], [ReemplazadoPorId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Transferencia_UserId_CuentaDestinoId] ON [Transferencia] ([UserId], [CuentaDestinoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Transferencia_UserId_CuentaOrigenId] ON [Transferencia] ([UserId], [CuentaOrigenId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Transferencia_UserId_Estado] ON [Transferencia] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Transferencia_UserId_Fecha] ON [Transferencia] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Usuario_Correo] ON [Usuario] ([Correo]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Usuario_Id_AvatarId] ON [Usuario] ([Id], [AvatarId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Venta_UserId_ClienteId] ON [Venta] ([UserId], [ClienteId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Venta_UserId_Estado] ON [Venta] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Venta_UserId_Fecha] ON [Venta] ([UserId], [Fecha]);';
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Venta_UserId_Numero] ON [Venta] ([UserId], [Numero]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Venta_UserId_PedidoId] ON [Venta] ([UserId], [PedidoId]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Venta_UserId_Situacion_Fecha] ON [Venta] ([UserId], [Situacion], [Fecha]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_Venta_UserId_Vencimiento] ON [Venta] ([UserId], [Vencimiento]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_VentaDetalle_UserId_Estado] ON [VentaDetalle] ([UserId], [Estado]);';
EXEC sys.sp_executesql N'CREATE INDEX [IX_VentaDetalle_UserId_ProductoId] ON [VentaDetalle] ([UserId], [ProductoId]);';
EXEC sys.sp_executesql N'ALTER TABLE [AjusteInventario] ADD CONSTRAINT [FK_AjusteInventario_MateriaPrima_UserId_MateriaPrimaId] FOREIGN KEY ([UserId], [MateriaPrimaId]) REFERENCES [MateriaPrima] ([UserId], [Id]);';
EXEC sys.sp_executesql N'ALTER TABLE [AjusteInventario] ADD CONSTRAINT [FK_AjusteInventario_Producto_UserId_ProductoId] FOREIGN KEY ([UserId], [ProductoId]) REFERENCES [Producto] ([UserId], [Id]);';
EXEC sys.sp_executesql N'ALTER TABLE [AjusteInventario] ADD CONSTRAINT [FK_AjusteInventario_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id]);';
EXEC sys.sp_executesql N'ALTER TABLE [Archivo] ADD CONSTRAINT [FK_Archivo_Usuario_UserId] FOREIGN KEY ([UserId]) REFERENCES [Usuario] ([Id]);';
EXEC sys.sp_executesql N'CREATE TABLE [dbo].[__EFMigrationsHistory] ([MigrationId] nvarchar(150) NOT NULL PRIMARY KEY, [ProductVersion] nvarchar(32) NOT NULL);';
EXEC sys.sp_executesql N'INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion) VALUES (N''20261228165846_Inicial'',N''10.0.16''), (N''20261228190057_RecuperacionSegura'',N''10.0.16''), (N''20261228203622_DocumentosComerciales'',N''10.0.16''), (N''20261228205047_CreditoDevolucion'',N''10.0.16''), (N''20261228220808_ComprasProduccion'',N''10.0.16''), (N''20261228223632_FinanzasYCaja'',N''10.0.16''), (N''20261228230422_FinanzasPersonales'',N''10.0.16''), (N''20261229022043_AvisosProgramados'',N''10.0.16'');';
EXEC sys.sp_executesql N'INSERT INTO [Usuario] ([Id],[Nombre],[Correo],[PasswordHash],[Rol],[Telefono],[IntentosFallidos],[BloqueadoHasta],[AvatarId],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy]) VALUES
(''30cd8d95-4280-400b-9913-5e528515e360'',N''Jesús Rivera'',N''jesus.rivera@neogear.pe'',N''AQAAAAIAAYagAAAAEKjbfSmQL7V2ytQXkD1EfaPKk+hyQp/V062HHfxYmz/GuMc/3Vl1QRjEXyKXCa82xw=='',N''Administrador'',N''999000360'',0,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Categoria] ([Id],[Nombre],[Descripcion],[Color],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''03bb5974-e9de-4c69-886c-34bb275d21dc'',N''Audio'',NULL,N''#7C3AED'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3a95f413-cd7a-4bd4-a104-5b7780f693a0'',N''Mouses'',NULL,N''#1E40AF'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''49b824be-72f0-4006-a6d0-2910d60baa69'',N''Mousepads'',NULL,N''#0F766E'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5121047a-8a33-4294-a40c-a2c7e895438f'',N''Poleras DTF'',NULL,N''#C2410C'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''843c4079-110c-462e-9b36-45d0b2e5b047'',N''Controles'',NULL,N''#BE185D'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''92ee9929-69f0-477c-b7af-0832697acf81'',N''Accesorios'',NULL,N''#B45309'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a73e477b-da67-40ae-8798-c5d7a356f5a1'',N''Teclados'',NULL,N''#0891B2'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b8fd8f57-9070-4f06-a577-b42a6d66bb90'',N''Polos DTF'',NULL,N''#475569'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [CategoriaFinanciera] ([Id],[Nombre],[Tipo],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''0ddafa85-b22c-4c99-bd52-b26ae4fc4faf'',N''Publicidad'',N''Egreso'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5b33e367-1363-419e-9aeb-76f517bdb6d7'',N''Devoluciones'',N''Egreso'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9238ac51-47dd-4454-bb41-7a3a426934d9'',N''Alquiler del local'',N''Egreso'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cb1aa1c9-8457-434a-8815-503a4fcc919d'',N''Ventas y anticipos'',N''Ingreso'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d02a6452-3de9-46bc-8343-201adbf745e1'',N''Compras'',N''Egreso'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [CategoriaPersonal] ([Id],[Nombre],[Tipo],[Icono],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''09133635-5c7f-48a9-974f-d4216a1e0c21'',N''Suscripciones'',N''Gasto'',N''subscriptions'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',N''Compras personales'',N''Gasto'',N''shopping_cart'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''80df39e2-e40a-41f3-9963-98ceaddc31b4'',N''Entretenimiento'',N''Gasto'',N''sports_esports'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Transporte'',N''Gasto'',N''bus'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b32ba4f8-1196-4abb-b825-7cb309a2474a'',N''Servicios'',N''Gasto'',N''bolt'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',N''Vivienda'',N''Gasto'',N''home'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Comida'',N''Gasto'',N''restaurant'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',N''Sueldo'',N''Ingreso'',N''work'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Cliente] ([Id],[Nombre],[Tipo],[Telefono],[Correo],[Distrito],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''03f835b8-abe4-47e3-b89a-89d4f1589e65'',N''Mateo Huamán'',N''Persona'',N''900360009'',N''cliente10@example.com'',N''Jesús María'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0925a404-f04d-4cc4-b5bd-dab4da229528'',N''Pixel Norte Gaming'',N''Empresa'',N''900360002'',N''cliente3@example.com'',N''Los Olivos'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''095cacc2-2473-463d-a476-4b51daac0de7'',N''Alonso Silva'',N''Persona'',N''900360011'',N''cliente12@example.com'',N''Barranco'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2d6b7bdc-e832-470b-85fa-b5f65f007235'',N''Camila Torres'',N''Persona'',N''900360004'',N''cliente5@example.com'',N''Breña'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2de54f18-e83a-46d0-9688-2f558233d6ed'',N''Valeria Ramos'',N''Persona'',N''900360008'',N''cliente9@example.com'',N''San Borja'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''43aa0b14-456c-4908-8de8-af57a3ea4ad1'',N''Andrea Quispe'',N''Persona'',N''900360006'',N''cliente7@example.com'',N''Lima'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4b8cbb55-b3f0-4b0e-8038-d4f20825802b'',N''Lucía Paredes'',N''Persona'',N''900360010'',N''cliente11@example.com'',N''La Molina'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5c11bdfb-f1a8-4107-b501-c010bea64925'',N''Diego Flores'',N''Persona'',N''900360007'',N''cliente8@example.com'',N''Miraflores'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''68323aca-9a9a-488a-bc39-a57df633a6b1'',N''Luis Salazar'',N''Persona'',N''900360005'',N''cliente6@example.com'',N''Pueblo Libre'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7a5eb5c7-b519-48ef-aa29-1721edb344e1'',N''Club Inka GG'',N''Empresa'',N''900360003'',N''cliente4@example.com'',N''Surco'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e2248d77-1e08-4753-b1a3-acef1f28220e'',N''Arena Lima LAN Center'',N''Empresa'',N''900360000'',N''cliente1@example.com'',N''Lince'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fc21d360-ed29-4d3f-be4b-38fd7e8b023c'',N''Cóndor eSports'',N''Empresa'',N''900360001'',N''cliente2@example.com'',N''San Miguel'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Cuenta] ([Id],[Nombre],[Espacio],[Tipo],[Banco],[Referencia],[SaldoInicial],[Saldo],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Caja tienda'',N''Negocio'',N''Efectivo'',NULL,NULL,1200,3221.55,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''733e4ce6-c9b3-410b-b462-3d93791010d9'',N''Efectivo'',N''Personal'',N''Efectivo'',NULL,NULL,400,400,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''BCP Negocio'',N''Negocio'',N''CuentaCorriente'',N''BCP'',NULL,18000,8824.5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cbbfb84f-65ea-4c04-a323-794a3d93f0fd'',N''Interbank Ahorro'',N''Personal'',N''Ahorros'',N''Interbank'',NULL,2400,2800,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''BBVA Sueldo'',N''Personal'',N''Sueldo'',N''BBVA'',NULL,1600,8020.6,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Yape Negocio'',N''Negocio'',N''BilleteraDigital'',N''BCP'',NULL,850,3655.5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [MetaAhorro] ([Id],[Nombre],[Monto],[HorizonteMeses],[Fecha],[AhorroMensualObjetivo],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''4a9f7de5-9b2f-4923-bf39-1e8d6486d2c3'',N''Fondo de emergencia'',6000,12,''2026-09-30T07:28:29.8006498'',500,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Negocio] ([Id],[Nombre],[Ruc],[Rubro],[Telefono],[Direccion],[Correo],[Moneda],[StockMinimoPorDefecto],[PreciosConIgv],[Alertas],[VentasAlCredito],[LogoId],[PasoCompletado],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''0014cd75-709e-45df-a8e1-f3f1b316fe10'',N''NeoGear Perú'',N''20601234565'',N''Periféricos gamer y moda DTF'',N''999000360'',N''C.C. Compuplaza, Av. Garcilaso de la Vega 1348, Lima'',N''jesus.rivera@neogear.pe'',N''PEN'',5,1,1,1,NULL,3,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Notificacion] ([Id],[ClaveAviso],[Tipo],[Titulo],[Detalle],[Espacio],[Ruta],[LeidaEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''f7e0a235-a5db-455d-bb53-04feda1b0890'',N''20261230/Agotado/productos/b3d12b76-e29f-479c-8b48-f1ab82776305'',N''Agotado'',N''Reponer existencias'',N''8BitDo Ultimate 2C: 0 unidades'',N''Negocio'',N''/negocio/productos/b3d12b76-e29f-479c-8b48-f1ab82776305'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fd92c1c2-3daa-4b7a-b21c-86c34cc5eff4'',N''20261230/StockBajo/productos/e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',N''StockBajo'',N''Reponer existencias'',N''HyperX Cloud II: 3 unidades'',N''Negocio'',N''/negocio/productos/e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Preferencias] ([Id],[EspacioInicial],[Idioma],[ZonaHoraria],[Notificaciones],[Stock],[Pedidos],[Vencimientos],[Presupuestos],[Pagos],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''cc6a49b4-9424-46be-9dcb-cc783e7f0f0e'',N''Negocio'',N''es-PE'',N''America/Lima'',1,1,1,1,1,1,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Proveedor] ([Id],[RazonSocial],[Ruc],[Rubro],[Contacto],[Telefono],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Pacific Gaming Imports'',N''20603501030'',N''Accesorios'',N''Fabiola Díaz'',N''901360003'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''63373824-35c4-400b-95af-2ead0dc347f4'',N''Textiles Gamarra SAC'',N''20603501048'',N''Polos y poleras'',N''Rosa Bravo'',N''901360004'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8bf1e192-30ab-46c6-bd36-f71aa9591a89'',N''Logitech Distribución Perú'',N''20603501013'',N''Mouses'',N''Sofía Castro'',N''901360001'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b6ed4aca-31e2-4ebc-a224-83375fb995f4'',N''Importaciones Andinas Tech SAC'',N''20603501005'',N''Periféricos ATK'',N''Daniel Rojas'',N''901360000'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cf1882da-7699-4736-9305-5b32b5208449'',N''Color DTF Lima'',N''20603501056'',N''Estampado'',N''Jaime Soto'',N''901360005'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''efe8e3b7-8069-4c82-bf01-519fc888f886'',N''Ajazz Perú Mayorista'',N''20603501021'',N''Teclados'',N''Renato Peña'',N''901360002'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Recordatorio] ([Id],[Titulo],[Detalle],[Fecha],[Monto],[Frecuencia],[Completado],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''887cad87-e2bc-47fc-9915-cb7274dcc07c'',N''Pagar internet'',NULL,''2027-01-02T07:28:29.8006498'',99,N''Mensual'',0,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [GastoHormiga] ([Id],[Descripcion],[CostoUnitario],[VecesAlMes],[Anio],[Mes],[CategoriaPersonalId],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''0bd616e9-2aac-48dd-9c41-53836941ea9a'',N''Snacks en tienda'',4.5,16,2026,10,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''14c5101b-d5e6-4069-a2d3-a9159a83cab1'',N''Snacks en tienda'',4.5,16,2026,7,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3d7132fd-9538-448d-9fe9-ba93eb007153'',N''Café para llevar'',8,10,2026,8,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''415bb3bb-04b8-4289-a6c6-826910da66e3'',N''Snacks en tienda'',4.5,16,2026,11,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5a397503-8396-479d-a43b-cfc1c78bf677'',N''Taxi corto'',11,5,2026,8,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5e616419-97ed-47b2-a1e4-2722b7edaf6f'',N''Snacks en tienda'',4.5,16,2026,9,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''60ff09f1-ee98-497d-b5aa-07f854922ae4'',N''Snacks en tienda'',4.5,16,2026,8,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''81c54aba-f0c3-4756-88c9-6cfd2a26b7f6'',N''Café para llevar'',8,12,2026,10,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''830e3ae7-c948-4c58-856b-10232bc5ba68'',N''Café para llevar'',8,14,2026,12,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9a67349e-bcfb-4597-b6f3-86a46990e3d1'',N''Snacks en tienda'',4.5,16,2026,12,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9d329113-1c82-46fc-bf1f-5441a811f419'',N''Taxi corto'',11,5,2026,9,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9fd1da8a-d8b4-4523-9b2a-cc65574f6e1b'',N''Taxi corto'',11,5,2026,11,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a12db92b-d7b1-4a52-aa38-8a7164544187'',N''Taxi corto'',11,5,2026,10,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cd5c4cfc-4798-4302-8973-d0702c535a7b'',N''Café para llevar'',8,9,2026,7,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d098ea31-dabc-4f50-bb8a-b5c7d57a9f70'',N''Taxi corto'',11,5,2026,12,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d967bc33-2b9a-47e4-9e16-a2530bff7dbf'',N''Taxi corto'',11,5,2026,7,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ddad353f-fcbf-4ce2-858f-cd542c9e8300'',N''Café para llevar'',8,13,2026,11,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fe0baa80-0530-4521-a868-d6244dc41dd7'',N''Café para llevar'',8,11,2026,9,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Presupuesto] ([Id],[CategoriaPersonalId],[Anio],[Mes],[Monto],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''055b1ad8-e2bd-4268-a769-35621009e6f6'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',2026,11,240,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''06d5d8d2-6c8b-47c9-a6ca-ff55d7458f65'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',2026,11,1200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0d8b5ca2-2646-48c4-b237-bb23f76294a8'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',2026,8,640,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0e34a5ef-f7a0-44c2-bd77-3e7d3e3a9bfa'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',2026,9,250,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0ec57195-1d13-43ce-ac8b-87ad1f1a8ea9'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',2026,8,250,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''131740b6-6c87-457b-ac51-74fa3bb9c683'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',2026,11,640,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''15e84662-7853-4646-bc0a-02ffc931dcff'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',2026,9,1200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1c257f02-48ec-4eb7-b46d-702d965691f5'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',2026,7,80,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1d1d588a-0122-4b58-aa2f-98aaac77ff12'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',2026,11,250,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1d21a1e4-7b76-4b7d-82de-04e26ef15de6'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',2026,8,200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2a22dc38-b364-443d-9104-e1bef28ae11b'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',2026,11,80,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2bd009b2-0f9a-4f76-afcf-fc8476b51726'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',2026,10,200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2f6b48e1-8f6b-4b0b-a336-c37189245078'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',2026,10,240,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''381213af-73c6-4a4a-94b9-ff6fc8e5d86d'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',2026,9,80,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''458db7b9-b5c3-4b45-ab83-2f99a51da6d7'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',2026,10,80,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4ca75499-0659-4821-9276-80c9ff44487b'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',2026,7,200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4d02f722-3d0a-40be-ac66-a9446ecc2b50'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',2026,10,640,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''503ecfc3-b5d7-44cb-babb-58785d2841f0'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',2026,9,240,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''50878c66-0c39-4383-9762-7fb0bb9f5309'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',2026,7,640,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''59bcb54d-f943-4625-b2d3-9416c09ff5f8'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',2026,11,200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5f49f527-1bd5-4404-8024-2f3cb4b06383'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',2026,7,180,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''60c4f083-104e-4245-85c5-ad2b5d9ee056'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',2026,12,240,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''61d208dc-4986-472e-9228-e11b882b25c7'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',2026,8,80,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''642f96c4-4c10-4b15-a6d4-8c6742f69f27'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',2026,12,1200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6806cfd7-8f5c-4011-b0f8-519f8c440af3'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',2026,10,180,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6b68124b-2b5b-4de3-b658-f6770441dbb7'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',2026,8,1200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6fa0b329-3607-48ca-bbcd-1d8154911508'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',2026,12,180,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''758be61b-51cf-4fbd-bf1d-689927767105'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',2026,9,180,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7aad9d03-578a-4619-97da-d1bb6fb158c1'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',2026,11,180,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7beabe07-f867-4ff7-b76a-2ff275d11dff'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',2026,12,250,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8018a8be-b0ca-41cf-bbf8-8a7139075edb'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',2026,8,180,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''82f7b9b2-1de1-4101-9f9e-36cc51f16b9f'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',2026,7,250,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''86213b96-3c3c-47d2-9c45-8b44d2a9b4f0'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',2026,8,240,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''88c2fd2b-f0ff-4d73-8ab5-34ea375d9f9e'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',2026,12,640,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9d6fbc01-09a1-4042-9a90-9fe2d6473487'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',2026,9,640,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b173d26a-4ec0-4ffe-9e42-76187abd7c95'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',2026,12,200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b892e7cc-d2b8-49f9-86c7-c660defbc87a'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',2026,12,80,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bdacc907-16b9-4f8e-a093-5552799a6251'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',2026,9,200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c4d15128-b9eb-4949-a639-95e3e8aa2a37'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',2026,10,1200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cef047a1-4fb0-4c34-9785-c4e98dde64c0'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',2026,7,240,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''dfbb7e18-5be8-4d03-b7f6-6a9de3ec5d9e'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',2026,7,1200,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f751f6c2-fa3a-4143-ab00-574f4acaeb16'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',2026,10,250,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Pedido] ([Id],[Numero],[ClienteId],[Canal],[Fecha],[FechaEntrega],[Total],[Anticipo],[PreciosConIgv],[SaldoPendiente],[Notas],[Situacion],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''08f805eb-ca6b-4e25-bdb8-633fd4d8c36a'',N''P-0011'',''4b8cbb55-b3f0-4b0e-8038-d4f20825802b'',N''Instagram'',''2026-12-25T07:28:29.8006498'',''2027-01-02T07:28:29.8006498'',139,0,NULL,139,N''Recojo en Compuplaza'',N''Pendiente'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''50339bd7-1171-4dc8-bc03-01ba7a4ea3b8'',N''P-0005'',''2d6b7bdc-e832-470b-85fa-b5f65f007235'',N''WhatsApp'',''2026-12-26T07:28:29.8006498'',''2027-01-03T07:28:29.8006498'',209,30,NULL,0,N''Recojo en Compuplaza'',N''Cancelado'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''68a21e49-8dd4-448b-b7ec-20ede3ca09d7'',N''P-0010'',''03f835b8-abe4-47e3-b89a-89d4f1589e65'',N''Tienda'',''2026-12-24T07:28:29.8006498'',''2027-01-01T07:28:29.8006498'',269,0,NULL,0,N''Recojo en Compuplaza'',N''Cancelado'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6c2f875d-683c-4854-b685-a508f5ab097c'',N''P-0012'',''095cacc2-2473-463d-a476-4b51daac0de7'',N''Telefono'',''2026-12-26T07:28:29.8006498'',''2027-01-03T07:28:29.8006498'',55,30,NULL,25,N''Recojo en Compuplaza'',N''EnPreparacion'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7ce7d9b4-45a9-4186-a119-efb9b45e7a4f'',N''P-0008'',''5c11bdfb-f1a8-4107-b501-c010bea64925'',N''Telefono'',''2026-12-22T07:28:29.8006498'',''2026-12-30T07:28:29.8006498'',84,0,NULL,84,N''Recojo en Compuplaza'',N''Listo'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8de2d715-8d75-49cc-bab7-8a5247319198'',N''P-0007'',''43aa0b14-456c-4908-8de8-af57a3ea4ad1'',N''Instagram'',''2026-12-28T07:28:29.8006498'',''2027-01-05T07:28:29.8006498'',59.9,30,NULL,29.9,N''Recojo en Compuplaza'',N''EnPreparacion'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9fbb039b-4e58-430f-bae6-7356cf5937b9'',N''P-0002'',''fc21d360-ed29-4d3f-be4b-38fd7e8b023c'',N''Tienda'',''2026-12-23T07:28:29.8006498'',''2026-12-31T07:28:29.8006498'',549,30,NULL,519,N''Recojo en Compuplaza'',N''EnPreparacion'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a4c3b458-768d-497d-86e9-319d5fbfdcc1'',N''P-0006'',''68323aca-9a9a-488a-bc39-a57df633a6b1'',N''Tienda'',''2026-12-27T07:28:29.8006498'',''2027-01-04T07:28:29.8006498'',249,0,NULL,249,N''Recojo en Compuplaza'',N''Pendiente'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b4a3e361-dc21-4d9c-a6e1-d01d1dcacf2c'',N''P-0009'',''2de54f18-e83a-46d0-9688-2f558233d6ed'',N''WhatsApp'',''2026-11-26T07:28:29.8006498'',''2026-12-04T07:28:29.8006498'',25,0,NULL,0,N''Recojo en Compuplaza'',N''Entregado'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d164420a-edf5-40d0-9589-93f3252e7194'',N''P-0001'',''e2248d77-1e08-4753-b1a3-acef1f28220e'',N''WhatsApp'',''2026-12-22T07:28:29.8006498'',''2026-12-30T07:28:29.8006498'',219.9,0,NULL,219.9,N''Recojo en Compuplaza'',N''Pendiente'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''dfc5fd21-eb6f-4e5c-9594-917a5207d5cf'',N''P-0004'',''7a5eb5c7-b519-48ef-aa29-1721edb344e1'',N''Telefono'',''2026-12-11T07:28:29.8006498'',''2026-12-19T07:28:29.8006498'',269,0,NULL,0,N''Recojo en Compuplaza'',N''Entregado'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ec70e176-0700-4f0b-bf9f-2f8537aafcfd'',N''P-0003'',''0925a404-f04d-4cc4-b5bd-dab4da229528'',N''Instagram'',''2026-12-24T07:28:29.8006498'',''2027-01-01T07:28:29.8006498'',199,30,NULL,169,N''Recojo en Compuplaza'',N''Listo'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [CierreCaja] ([Id],[CuentaId],[Espacio],[Fecha],[Esperado],[Contado],[Observacion],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''a88daba7-a6c4-4cab-8b61-7b1e92fd5d29'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',''2026-12-30T07:28:29.8006498'',3221.55,3221.55,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [GastoPersonal] ([Id],[Descripcion],[CategoriaPersonalId],[Tipo],[Monto],[Frecuencia],[DiaPago],[Fecha],[CuentaId],[Espacio],[OrigenId],[ProximaEjecucion],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''02cb46a1-7dc0-48c8-8b0f-a39aec8acaf3'',N''Transporte'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Variable'',169,N''Unica'',5,''2026-08-05T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''124de21b-596b-4a3a-97cd-183171ab2b1b'',N''Suscripciones'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',N''Fijo'',69.9,N''Mensual'',17,''2026-12-17T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,''2027-01-17T05:00:00'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''131919dc-c3f6-4ced-9d79-00272b0b42ed'',N''Vivienda'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',N''Fijo'',1100,N''Mensual'',8,''2026-11-08T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''205e588d-4f79-4749-9644-3da2d3820429'',N''Servicios'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',N''Fijo'',210,N''Mensual'',14,''2026-12-14T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,''2027-01-14T05:00:00'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''22770c0c-567d-45ba-abf0-5cdeda309398'',N''Transporte'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Variable'',173,N''Unica'',5,''2026-09-05T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2398316c-7e61-4f7d-b09f-7038382a9f69'',N''Vivienda'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',N''Fijo'',1100,N''Mensual'',8,''2026-09-08T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''27fb3959-2ab6-4aa4-83d9-e36a8fb51a57'',N''Suscripciones'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',N''Fijo'',69.9,N''Mensual'',17,''2026-07-17T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2ab606f8-220e-4a91-8ad9-1ada88eb6c67'',N''Comida'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Variable'',560,N''Unica'',2,''2026-07-02T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2c714e19-c45b-420c-96ac-9b08ac026b60'',N''Comida'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Variable'',576,N''Unica'',2,''2026-11-02T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2c7a55fd-6dd6-4a8c-a671-9c6a8c56011b'',N''Suscripciones'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',N''Fijo'',69.9,N''Mensual'',17,''2026-10-17T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''36319b8c-fed8-4354-afaa-e13ef5946469'',N''Transporte'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Variable'',181,N''Unica'',5,''2026-11-05T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3e072eb7-ef1a-42c5-a5f8-6ed7e6ea8985'',N''Servicios'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',N''Fijo'',210,N''Mensual'',14,''2026-11-14T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3e31fd0f-5b8c-492e-bc59-c41a5bd8b12e'',N''Compras personales'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',N''Variable'',239,N''Unica'',20,''2026-08-20T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''48f28e7b-7502-4521-a877-72f32aebd662'',N''Suscripciones'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',N''Fijo'',69.9,N''Mensual'',17,''2026-09-17T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4b42d952-208b-4876-83d7-473e6685cd7f'',N''Comida'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Variable'',572,N''Unica'',2,''2026-10-02T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4e6cd51e-c188-4910-bf7a-067ee00aab31'',N''Vivienda'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',N''Fijo'',1100,N''Mensual'',8,''2026-08-08T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''595e760d-1607-42b0-a82a-c83bdf20abcb'',N''Transporte'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Variable'',185,N''Unica'',5,''2026-12-05T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5a48d1bc-62f9-42be-95f5-65ff29ebce8f'',N''Compras personales'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',N''Variable'',251,N''Unica'',20,''2026-11-20T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5dcf4840-d9e8-47aa-89ae-0f15566fa33b'',N''Vivienda'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',N''Fijo'',1100,N''Mensual'',8,''2026-10-08T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''63cad223-e7c8-4911-9ea9-c4ec329a7eb0'',N''Entretenimiento'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',N''Variable'',150,N''Unica'',11,''2026-07-11T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6703809e-bfdc-45c9-b0b7-17ae389b482c'',N''Compras personales'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',N''Variable'',255,N''Unica'',20,''2026-12-20T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6897c069-74cf-4057-9954-252d586b12b4'',N''Suscripciones'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',N''Fijo'',69.9,N''Mensual'',17,''2026-08-17T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''69b8fa3e-7e8c-4a23-b523-b17766800e33'',N''Servicios'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',N''Fijo'',210,N''Mensual'',14,''2026-10-14T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6b75cd9a-bc0a-4e98-b161-20f5c1023efa'',N''Transporte'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Variable'',165,N''Unica'',5,''2026-07-05T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6fd1fc1b-7aca-498e-8236-73659bcbe529'',N''Suscripciones'',''09133635-5c7f-48a9-974f-d4216a1e0c21'',N''Fijo'',69.9,N''Mensual'',17,''2026-11-17T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7003b797-e3d4-48d7-bd41-a780e930c616'',N''Compras personales'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',N''Variable'',243,N''Unica'',20,''2026-09-20T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''712aba6b-8e93-4200-a72c-e22807142f57'',N''Entretenimiento'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',N''Variable'',162,N''Unica'',11,''2026-10-11T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7995a52b-b5fb-44ff-8b83-2821b91fada4'',N''Vivienda'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',N''Fijo'',1100,N''Mensual'',8,''2026-07-08T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8cac8fb7-bef1-4023-b80d-92a6f1af3dcf'',N''Transporte'',''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',N''Variable'',177,N''Unica'',5,''2026-10-05T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''900e6518-3134-413a-ad02-854a41560ec8'',N''Compras personales'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',N''Variable'',247,N''Unica'',20,''2026-10-20T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''95c3929e-83b5-4e3e-8dd6-ad390328d6dc'',N''Servicios'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',N''Fijo'',210,N''Mensual'',14,''2026-09-14T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9e4da85e-1455-4d69-a52c-132533e74cc3'',N''Servicios'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',N''Fijo'',210,N''Mensual'',14,''2026-07-14T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ac7f2efd-6bf2-4df8-a71c-3e75694c1f21'',N''Entretenimiento'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',N''Variable'',154,N''Unica'',11,''2026-08-11T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b4516171-f51e-4c06-8007-0c847e6c6303'',N''Entretenimiento'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',N''Variable'',166,N''Unica'',11,''2026-11-11T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bb474f19-3dea-4838-9119-8489200c1309'',N''Vivienda'',''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',N''Fijo'',1100,N''Mensual'',8,''2026-12-08T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,''2027-01-08T05:00:00'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ca64f59f-6146-4ede-a73b-ee8faefc40d4'',N''Comida'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Variable'',580,N''Unica'',2,''2026-12-02T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e207d897-57bc-4cb3-bb31-1ca8a383633b'',N''Compras personales'',''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',N''Variable'',235,N''Unica'',20,''2026-07-20T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e301b40a-06c1-4f34-ae64-73b7e6c65fda'',N''Entretenimiento'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',N''Variable'',158,N''Unica'',11,''2026-09-11T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ea108fd0-cacb-4fae-9a47-a71b90b95843'',N''Comida'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Variable'',564,N''Unica'',2,''2026-08-02T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f0013dda-8bd3-4240-a636-e9f96c369481'',N''Comida'',''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',N''Variable'',568,N''Unica'',2,''2026-09-02T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f4ee2ea9-17b8-4d63-bf75-a9e4619667cb'',N''Servicios'',''b32ba4f8-1196-4abb-b825-7cb309a2474a'',N''Fijo'',210,N''Mensual'',14,''2026-08-14T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f7e183a1-cdfb-4882-a216-ddb305bdef4e'',N''Entretenimiento'',''80df39e2-e40a-41f3-9963-98ceaddc31b4'',N''Variable'',170,N''Unica'',11,''2026-12-11T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [IngresoPersonal] ([Id],[Nombre],[Tipo],[Monto],[Frecuencia],[DiaCobro],[Fecha],[CuentaId],[Espacio],[CategoriaPersonalId],[OrigenId],[ProximaEjecucion],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''13174324-5a5b-4410-83ac-de6e0e450745'',N''Sueldo por soporte técnico'',N''Fijo'',3600,N''Mensual'',1,''2026-07-01T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3d5ea352-84d8-414d-9dd7-93357ffc363a'',N''Sueldo por soporte técnico'',N''Fijo'',3600,N''Mensual'',1,''2026-10-01T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6e7e5bff-c587-490c-9e0c-c19111764c6f'',N''Sueldo por soporte técnico'',N''Fijo'',3600,N''Mensual'',1,''2026-12-01T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',NULL,''2027-01-01T05:00:00'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''73c53cf6-b2a9-4f8a-80dc-7e57b3bf15ae'',N''Sueldo por soporte técnico'',N''Fijo'',3600,N''Mensual'',1,''2026-09-01T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e40a5736-8753-45bb-bc23-75327b2eddb9'',N''Sueldo por soporte técnico'',N''Fijo'',3600,N''Mensual'',1,''2026-08-01T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e45fcba7-7e93-454a-b6ab-b91e0ccc9510'',N''Sueldo por soporte técnico'',N''Fijo'',3600,N''Mensual'',1,''2026-11-01T05:00:00'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Transferencia] ([Id],[CuentaOrigenId],[CuentaDestinoId],[Monto],[Concepto],[Fecha],[Tipo],[AnuladaEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''0950a49f-d1d2-4e3d-a48b-6dd26fadac83'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',''cbbfb84f-65ea-4c04-a323-794a3d93f0fd'',400,N''Retiro para ahorro'',''2026-12-23T07:28:29.8006498'',N''RetiroPropietario'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Compra] ([Id],[ProveedorId],[NombreProveedor],[Comprobante],[Fecha],[Condicion],[CuentaId],[Espacio],[Total],[Situacion],[AdjuntoId],[AnuladaEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''0f817243-e6d2-49c1-bbf2-517ba1e14f9f'',''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Pacific Gaming Imports'',N''F001-000003'',''2026-08-09T07:28:29.8006498'',N''Contado'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',774,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3a1072aa-313f-4d23-b198-5cd0c613e8cf'',''b6ed4aca-31e2-4ebc-a224-83375fb995f4'',N''Importaciones Andinas Tech SAC'',N''F001-000006'',''2026-08-23T07:28:29.8006498'',N''Contado'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',972,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4a2e5a1a-da76-4270-ac8c-d97304599ff1'',''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Pacific Gaming Imports'',N''F001-000007'',''2026-11-20T07:28:29.8006498'',N''Credito30'',NULL,N''Negocio'',144,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a098fb23-cda7-4e67-829b-34ce46ae7018'',''efe8e3b7-8069-4c82-bf01-519fc888f886'',N''Ajazz Perú Mayorista'',N''F001-000004'',''2026-08-13T07:28:29.8006498'',N''Contado'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',1050,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''af8cd84f-64b9-4a6a-985d-2fc0c2d1f69a'',''8bf1e192-30ab-46c6-bd36-f71aa9591a89'',N''Logitech Distribución Perú'',N''F001-000002'',''2026-08-04T07:28:29.8006498'',N''Credito15'',NULL,N''Negocio'',2388,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bfdb65b6-cbd0-476c-b00f-eef742350fa0'',''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Pacific Gaming Imports'',N''F001-000009'',''2026-12-26T07:28:29.8006498'',N''Credito30'',NULL,N''Negocio'',48,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c396090c-2700-4d69-8c97-91f89db11f0d'',''b6ed4aca-31e2-4ebc-a224-83375fb995f4'',N''Importaciones Andinas Tech SAC'',N''F001-000001'',''2026-07-31T07:28:29.8006498'',N''Contado'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',870,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d5109185-15a5-4af8-b3a7-2e01ae31a108'',''efe8e3b7-8069-4c82-bf01-519fc888f886'',N''Ajazz Perú Mayorista'',N''F001-000005'',''2026-08-17T07:28:29.8006498'',N''Contado'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',828,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e824d33f-d6f2-4925-8e95-6d667c8fb0b8'',''cf1882da-7699-4736-9305-5b32b5208449'',N''Color DTF Lima'',N''DTF1-000016'',''2026-08-22T07:28:29.8006498'',N''Contado'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',132.5,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f77ee7b8-281e-4f2b-a7e4-fa6c17e99b38'',''b6ed4aca-31e2-4ebc-a224-83375fb995f4'',N''Importaciones Andinas Tech SAC'',N''F001-000008'',''2026-12-21T07:28:29.8006498'',N''Credito15'',NULL,N''Negocio'',234,N''Registrada'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [MateriaPrima] ([Id],[Nombre],[Unidad],[Costo],[StockInicial],[Stock],[StockMinimo],[ProveedorId],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''1077144a-5702-4d93-b4a9-aac36c5f4af2'',N''Film DTF'',N''m'',10,20,18,4,''cf1882da-7699-4736-9305-5b32b5208449'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',N''Tinta DTF CMYK'',N''g'',0.1,500,350,100,''cf1882da-7699-4736-9305-5b32b5208449'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''71b68f78-1a36-424a-b2cc-09c18747ff66'',N''Polvo termoadhesivo'',N''g'',0.05,350,100,70,''cf1882da-7699-4736-9305-5b32b5208449'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''75649352-2f80-437a-97e1-b97b796aba6d'',N''Polera franela'',N''und'',42,50,30,10,''63373824-35c4-400b-95af-2ead0dc347f4'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d2e64567-d37a-4ccc-a995-1374e454ed11'',N''Polo algodón 30/1'',N''und'',16,50,30,10,''63373824-35c4-400b-95af-2ead0dc347f4'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Producto] ([Id],[Sku],[Nombre],[CategoriaId],[ProveedorId],[Ubicacion],[Descripcion],[Costo],[Precio],[StockInicial],[Stock],[StockMinimo],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',N''MOU-ATK-PH'',N''ATK Phantom'',''3a95f413-cd7a-4bd4-a104-5b7780f693a0'',''b6ed4aca-31e2-4ebc-a224-83375fb995f4'',N''Estante 1-1'',NULL,145,219.9,12,12,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',N''TEC-ATK-68'',N''ATK 68 HE'',''a73e477b-da67-40ae-8798-c5d7a356f5a1'',''b6ed4aca-31e2-4ebc-a224-83375fb995f4'',N''Estante 2-1'',NULL,162,249,5,8,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''37b23c53-6aec-4b31-bdb2-055e8f296270'',N''HOD-PIX-M'',N''Polera DTF Pixel M'',''5121047a-8a33-4294-a40c-a2c7e895438f'',''63373824-35c4-400b-95af-2ead0dc347f4'',N''Estante 3-4'',NULL,52,109,6,12,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''603c053a-298e-4ec5-8f00-333cd9f90c08'',N''POL-NEO-L'',N''Polo DTF Neon L'',''b8fd8f57-9070-4f06-a577-b42a6d66bb90'',''63373824-35c4-400b-95af-2ead0dc347f4'',N''Estante 3-3'',NULL,26,59,5,11,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6bd99f75-3389-4487-9410-0588f8ecc6fb'',N''TEC-AJ-680'',N''Ajazz AK680 Max'',''a73e477b-da67-40ae-8798-c5d7a356f5a1'',''efe8e3b7-8069-4c82-bf01-519fc888f886'',N''Estante 1-5'',NULL,138,209,6,8,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''70421272-ec6b-4663-a9c5-11fe9641ebf3'',N''PAD-NG-XL'',N''Mousepad Neo XL 90 × 40'',''49b824be-72f0-4006-a6d0-2910d60baa69'',''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Estante 2-2'',NULL,24,59.9,19,20,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''809df547-d018-4fa7-8eb6-eaca4c5861fd'',N''POL-DRG-M'',N''Polo DTF Dragón M'',''b8fd8f57-9070-4f06-a577-b42a6d66bb90'',''63373824-35c4-400b-95af-2ead0dc347f4'',N''Estante 3-2'',NULL,26,55,6,13,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9f87e098-c7ef-48c2-a267-bf981111fdf9'',N''MOU-AS-R5'',N''Attack Shark R5 Ultra'',''3a95f413-cd7a-4bd4-a104-5b7780f693a0'',''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Estante 1-3'',NULL,129,199,8,10,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a01c370f-15e2-4906-9be3-89d6432a305f'',N''PAD-ATK-SKY'',N''Mousepad ATK Sky Pro'',''49b824be-72f0-4006-a6d0-2910d60baa69'',''b6ed4aca-31e2-4ebc-a224-83375fb995f4'',N''Estante 2-3'',NULL,39,84,14,18,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b3865d04-1e4f-4cc9-9391-b7384c7df646'',N''ACC-GRIP'',N''Grips antideslizantes Superlight'',''92ee9929-69f0-477c-b7af-0832697acf81'',''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Estante 2-4'',NULL,8,25,15,17,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b3d12b76-e29f-479c-8b48-f1ab82776305'',N''PAD-8BIT-2C'',N''8BitDo Ultimate 2C'',''843c4079-110c-462e-9b36-45d0b2e5b047'',''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Estante 3-1'',NULL,76,139,3,0,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',N''AUD-HYP-C2'',N''HyperX Cloud II'',''03bb5974-e9de-4c69-886c-34bb275d21dc'',''1a43fe32-0181-4f8d-b195-5af5b85edce9'',N''Estante 2-5'',NULL,177,269,7,3,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',N''TEC-AJ-820'',N''Ajazz AK820 Max HE'',''a73e477b-da67-40ae-8798-c5d7a356f5a1'',''efe8e3b7-8069-4c82-bf01-519fc888f886'',N''Estante 1-4'',NULL,175,269,9,9,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',N''HOD-ATK-L'',N''Polera DTF Arcade L'',''5121047a-8a33-4294-a40c-a2c7e895438f'',''63373824-35c4-400b-95af-2ead0dc347f4'',N''Estante 3-5'',NULL,52,119,5,12,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''eb069e2e-caed-452b-a273-4b7ad8718895'',N''MOU-LOG-GPX2'',N''Logitech G Pro X Superlight 2'',''3a95f413-cd7a-4bd4-a104-5b7780f693a0'',''8bf1e192-30ab-46c6-bd36-f71aa9591a89'',N''Estante 1-2'',NULL,398,549,7,9,5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [AjusteInventario] ([Id],[MateriaPrimaId],[ProductoId],[Aumentar],[Cantidad],[Motivo],[Observacion],[Fecha],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''14b94178-57cb-4f8d-b9ec-e0a440745979'',NULL,''b3865d04-1e4f-4cc9-9391-b7384c7df646'',0,1,N''Muestra'',N''Grips de exhibición'',''2026-12-28T07:28:29.8006498'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [PedidoHistorialEstado] ([Id],[PedidoId],[Situacion],[Fecha],[Observacion],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''15dea256-3b90-46a3-be18-b7b8282abc94'',''dfc5fd21-eb6f-4e5c-9594-917a5207d5cf'',N''Pendiente'',''2026-12-11T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1c808eea-8ef5-4258-b2a7-41948f8b9cda'',''dfc5fd21-eb6f-4e5c-9594-917a5207d5cf'',N''EnPreparacion'',''2026-12-11T10:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''280c954f-a930-41f3-9b48-ef0fa7730d20'',''ec70e176-0700-4f0b-bf9f-2f8537aafcfd'',N''Pendiente'',''2026-12-24T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''29ed16a3-2b84-4f30-9309-2d3ee9c2f7ff'',''7ce7d9b4-45a9-4186-a119-efb9b45e7a4f'',N''Listo'',''2026-12-22T13:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2f9c701b-049c-4c71-a909-b9b75dc4aa5b'',''7ce7d9b4-45a9-4186-a119-efb9b45e7a4f'',N''EnPreparacion'',''2026-12-22T10:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''436ef4eb-4b43-460c-934a-d259a5da9b00'',''8de2d715-8d75-49cc-bab7-8a5247319198'',N''Pendiente'',''2026-12-28T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''48933b69-3d06-4a08-b7aa-af147009ce5f'',''50339bd7-1171-4dc8-bc03-01ba7a4ea3b8'',N''Cancelado'',''2026-12-26T19:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5353633c-9f6e-49ed-b2fc-c8971efc5516'',''d164420a-edf5-40d0-9589-93f3252e7194'',N''Pendiente'',''2026-12-22T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''57fe25af-72c1-4222-a6b6-8dfe6290542d'',''ec70e176-0700-4f0b-bf9f-2f8537aafcfd'',N''Listo'',''2026-12-24T13:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5cfca752-72bb-481c-8fda-be6c21a732b7'',''ec70e176-0700-4f0b-bf9f-2f8537aafcfd'',N''EnPreparacion'',''2026-12-24T10:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5dead725-da37-4480-9524-4d3dcccda9d2'',''6c2f875d-683c-4854-b685-a508f5ab097c'',N''EnPreparacion'',''2026-12-26T10:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''67ba02a6-abff-4087-b841-10ae3eb11dda'',''dfc5fd21-eb6f-4e5c-9594-917a5207d5cf'',N''Entregado'',''2026-12-19T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''75f88974-998a-4172-91de-6ad82e97e809'',''a4c3b458-768d-497d-86e9-319d5fbfdcc1'',N''Pendiente'',''2026-12-27T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''779f8a93-1c6a-4071-bbc5-4e308fe72626'',''08f805eb-ca6b-4e25-bdb8-633fd4d8c36a'',N''Pendiente'',''2026-12-25T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7c60f273-8086-4c2d-ad45-08c29a168cf0'',''68a21e49-8dd4-448b-b7ec-20ede3ca09d7'',N''Cancelado'',''2026-12-24T19:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7eabf2b9-ec64-4ed3-881f-cda75203db58'',''9fbb039b-4e58-430f-bae6-7356cf5937b9'',N''Pendiente'',''2026-12-23T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8a3c5077-e6a6-48cb-aa8c-56505ec31bf1'',''b4a3e361-dc21-4d9c-a6e1-d01d1dcacf2c'',N''Pendiente'',''2026-11-26T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a5341d72-f622-48aa-9e66-5196022f34bb'',''68a21e49-8dd4-448b-b7ec-20ede3ca09d7'',N''Pendiente'',''2026-12-24T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a5db0325-224b-4f82-a7d3-e2fb00cc0264'',''b4a3e361-dc21-4d9c-a6e1-d01d1dcacf2c'',N''EnPreparacion'',''2026-11-26T10:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a612502f-27d2-4679-823d-4672515e0761'',''b4a3e361-dc21-4d9c-a6e1-d01d1dcacf2c'',N''Listo'',''2026-11-26T13:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e2015b68-3772-4dc5-bf00-dd897530207f'',''6c2f875d-683c-4854-b685-a508f5ab097c'',N''Pendiente'',''2026-12-26T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ef5b0ac8-c817-4d43-94a5-6641323c9ec7'',''dfc5fd21-eb6f-4e5c-9594-917a5207d5cf'',N''Listo'',''2026-12-11T13:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f1b7aa9c-c2a8-4308-95cb-81f02a77eaa0'',''8de2d715-8d75-49cc-bab7-8a5247319198'',N''EnPreparacion'',''2026-12-28T10:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f6cc988a-8d5d-405a-b391-acabbf5d3142'',''50339bd7-1171-4dc8-bc03-01ba7a4ea3b8'',N''Pendiente'',''2026-12-26T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f710a528-1bcd-4ad5-8569-a1189f7735cd'',''9fbb039b-4e58-430f-bae6-7356cf5937b9'',N''EnPreparacion'',''2026-12-23T10:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fc91dfa5-8591-4bcd-b38b-994132b11c4d'',''7ce7d9b4-45a9-4186-a119-efb9b45e7a4f'',N''Pendiente'',''2026-12-22T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fd14297d-73cd-4dad-a1f2-513f375cf9cd'',''b4a3e361-dc21-4d9c-a6e1-d01d1dcacf2c'',N''Entregado'',''2026-12-04T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Venta] ([Id],[Numero],[ClienteId],[NombreCliente],[PreciosConIgv],[PedidoId],[Fecha],[Vencimiento],[Subtotal],[Descuento],[BaseImponible],[Igv],[Total],[SaldoPendiente],[Metodo],[MontoRecibido],[Vuelto],[Situacion],[AnuladaEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''0a849591-6fec-4a15-800b-d993e5a15642'',N''B001-000039'',NULL,NULL,NULL,NULL,''2026-11-25T07:28:29.8006498'',NULL,55,0,46.61,8.39,55,0,N''Yape'',55,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3104440e-857a-4c84-819b-04f5efd70ebd'',N''B001-000028'',NULL,NULL,NULL,NULL,''2026-10-23T07:28:29.8006498'',NULL,84,0,71.19,12.81,84,0,N''Plin'',84,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5b9edffe-0039-4422-b387-8f0379b70606'',N''B001-000006'',NULL,NULL,NULL,NULL,''2026-08-18T07:28:29.8006498'',NULL,119,0,100.85,18.15,119,0,N''Transferencia'',119,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b6d04964-93f4-4726-806a-a1046d2aea3b'',N''B001-000017'',NULL,NULL,NULL,NULL,''2026-09-20T07:28:29.8006498'',NULL,269,0,227.97,41.03,269,0,N''Tarjeta'',269,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0a44f5c4-1bf3-4e5b-bfff-57718fb2ac94'',N''B001-000032'',''43aa0b14-456c-4908-8de8-af57a3ea4ad1'',NULL,NULL,NULL,''2026-11-04T07:28:29.8006498'',NULL,538,0,455.93,82.07,538,0,N''Tarjeta'',538,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1048fdac-d097-465f-8bed-91ce5c865838'',N''B001-000038'',''e2248d77-1e08-4753-b1a3-acef1f28220e'',NULL,NULL,NULL,''2026-11-22T07:28:29.8006498'',NULL,118,0,100,18,118,0,N''Plin'',118,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1396a267-1024-423b-8620-686a0d11f273'',N''B001-000040'',''4b8cbb55-b3f0-4b0e-8038-d4f20825802b'',NULL,NULL,NULL,''2026-11-28T07:28:29.8006498'',NULL,139,0,117.8,21.2,139,0,N''Efectivo'',139,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2072e456-eddf-4427-b263-be0973ee5282'',N''B001-000008'',''43aa0b14-456c-4908-8de8-af57a3ea4ad1'',NULL,NULL,NULL,''2026-08-24T07:28:29.8006498'',NULL,118,5,95.76,17.24,113,0,N''Plin'',113,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''21177180-c684-4bc0-94ce-33dac98304d4'',N''B001-000012'',''0925a404-f04d-4cc4-b5bd-dab4da229528'',NULL,NULL,NULL,''2026-09-05T07:28:29.8006498'',NULL,25,0,21.19,3.81,25,0,N''Tarjeta'',25,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''263dd4da-f651-47ff-ae39-c5748cfd6a94'',N''B001-000013'',''fc21d360-ed29-4d3f-be4b-38fd7e8b023c'',NULL,NULL,NULL,''2026-09-08T07:28:29.8006498'',NULL,84,0,71.19,12.81,84,0,N''Plin'',84,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''286bd4dd-ad50-4e61-a782-e4da300a70b3'',N''B001-000026'',''e2248d77-1e08-4753-b1a3-acef1f28220e'',NULL,NULL,NULL,''2026-10-17T07:28:29.8006498'',NULL,538,0,455.93,82.07,538,0,N''Transferencia'',538,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2957cad7-4832-4c66-be49-b01d2bfac86a'',N''B001-000010'',''2d6b7bdc-e832-470b-85fa-b5f65f007235'',NULL,NULL,NULL,''2026-08-30T07:28:29.8006498'',NULL,139,0,117.8,21.2,139,0,N''Efectivo'',139,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''30e4a7a9-2c11-4765-93d6-581fbf96f0fc'',N''B001-000036'',''0925a404-f04d-4cc4-b5bd-dab4da229528'',NULL,NULL,NULL,''2026-11-16T07:28:29.8006498'',NULL,119,5,96.61,17.39,114,0,N''Transferencia'',114,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''34b2f43e-91aa-4ec4-9f78-8bb2c2532d96'',N''B001-000046'',''2d6b7bdc-e832-470b-85fa-b5f65f007235'',NULL,NULL,NULL,''2026-12-16T07:28:29.8006498'',NULL,209,0,177.12,31.88,209,0,N''Transferencia'',209,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3ebe7ad2-9698-4c1b-8299-cf1ada8f5b58'',N''B001-000049'',''fc21d360-ed29-4d3f-be4b-38fd7e8b023c'',NULL,NULL,NULL,''2026-12-25T07:28:29.8006498'',NULL,549,0,465.25,83.75,549,0,N''Yape'',549,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''42859860-81a9-498f-bbf0-d816183fc7a7'',N''B001-000004'',''4b8cbb55-b3f0-4b0e-8038-d4f20825802b'',NULL,NULL,NULL,''2026-08-12T07:28:29.8006498'',NULL,549,0,465.25,83.75,549,0,N''Yape'',549,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''47036ac5-0235-44ce-8ccd-81c0876f9722'',N''B001-000041'',''03f835b8-abe4-47e3-b89a-89d4f1589e65'',NULL,NULL,NULL,''2026-12-01T07:28:29.8006498'',''2026-12-16T07:28:29.8006498'',269,0,227.97,41.03,269,134.5,N''Transferencia'',134.5,0,N''Parcial'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''476dd69f-ce53-4a5a-be46-b7cbc100544d'',N''B001-000035'',''7a5eb5c7-b519-48ef-aa29-1721edb344e1'',NULL,NULL,NULL,''2026-11-13T07:28:29.8006498'',''2026-11-28T07:28:29.8006498'',219.9,0,186.36,33.54,219.9,109.95,N''Efectivo'',109.95,0,N''Parcial'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''52332ff0-7a0c-41f1-ab3c-bb54db2325b0'',N''B001-000044'',''43aa0b14-456c-4908-8de8-af57a3ea4ad1'',NULL,NULL,NULL,''2026-12-10T07:28:29.8006498'',NULL,119.8,0,101.53,18.27,119.8,0,N''Yape'',119.8,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''62a4ecd6-b00e-4ac6-8535-6f51a630e418'',N''B001-000018'',''2de54f18-e83a-46d0-9688-2f558233d6ed'',NULL,NULL,NULL,''2026-09-23T07:28:29.8006498'',NULL,199,0,168.64,30.36,199,0,N''Plin'',199,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''66b5831a-c4ce-4edb-a9be-3d1dbe1cca7f'',N''B001-000045'',''68323aca-9a9a-488a-bc39-a57df633a6b1'',NULL,NULL,NULL,''2026-12-13T07:28:29.8006498'',NULL,249,0,211.02,37.98,249,0,N''Efectivo'',249,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''698cb310-984b-4a5a-a854-fb366ff105f2'',N''B001-000019'',''5c11bdfb-f1a8-4107-b501-c010bea64925'',NULL,NULL,NULL,''2026-09-26T07:28:29.8006498'',NULL,549,0,465.25,83.75,549,0,N''Yape'',549,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6d2b6da6-dc66-4ad5-af00-c7c7b4d63256'',N''B001-000029'',''03f835b8-abe4-47e3-b89a-89d4f1589e65'',NULL,NULL,NULL,''2026-10-26T07:28:29.8006498'',NULL,59.9,5,46.53,8.37,54.9,0,N''Yape'',54.9,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7af62c78-5f8d-49f6-89bc-6e2c02860630'',N''B001-000020'',''43aa0b14-456c-4908-8de8-af57a3ea4ad1'',NULL,NULL,NULL,''2026-09-29T07:28:29.8006498'',NULL,439.8,0,372.71,67.09,439.8,0,N''Efectivo'',439.8,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''86c61ec0-2b2f-4f10-81d6-05e87bb4edfd'',N''B001-000037'',''fc21d360-ed29-4d3f-be4b-38fd7e8b023c'',NULL,NULL,NULL,''2026-11-19T07:28:29.8006498'',NULL,109,0,92.37,16.63,109,0,N''Tarjeta'',109,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''93000d56-854c-4852-a14f-36d71ed1a291'',N''B001-000034'',''2d6b7bdc-e832-470b-85fa-b5f65f007235'',NULL,NULL,NULL,''2026-11-10T07:28:29.8006498'',NULL,549,0,465.25,83.75,549,0,N''Yape'',549,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''95b69380-ea8c-48b8-ac32-a2bfe84f5b05'',N''B001-000007'',''5c11bdfb-f1a8-4107-b501-c010bea64925'',NULL,NULL,NULL,''2026-08-21T07:28:29.8006498'',NULL,109,0,92.37,16.63,109,0,N''Tarjeta'',109,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''97f8a6e8-2e42-4102-99b9-47333a744e51'',N''B001-000023'',''7a5eb5c7-b519-48ef-aa29-1721edb344e1'',NULL,NULL,NULL,''2026-10-08T07:28:29.8006498'',NULL,59,0,50,9,59,0,N''Plin'',59,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9b3b1c61-de58-4b77-869a-ee8a49cf5a18'',N''B001-000043'',''5c11bdfb-f1a8-4107-b501-c010bea64925'',NULL,NULL,NULL,''2026-12-07T07:28:29.8006498'',NULL,84,5,66.95,12.05,79,0,N''Plin'',79,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a7bee446-dcd9-4d61-9f93-1f38136e9bbc'',N''B001-000016'',''4b8cbb55-b3f0-4b0e-8038-d4f20825802b'',NULL,NULL,NULL,''2026-09-17T07:28:29.8006498'',NULL,209,0,177.12,31.88,209,0,N''Transferencia'',209,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a85f6d45-aae4-4d75-bce7-25c3ca262c3b'',N''B001-000048'',''0925a404-f04d-4cc4-b5bd-dab4da229528'',NULL,NULL,NULL,''2026-12-22T07:28:29.8006498'',''2027-01-06T07:28:29.8006498'',199,0,168.64,30.36,199,99.5,N''Plin'',99.5,0,N''Parcial'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bb635a19-46b7-477c-962f-819351433066'',N''B001-000027'',''095cacc2-2473-463d-a476-4b51daac0de7'',NULL,NULL,NULL,''2026-10-20T07:28:29.8006498'',NULL,25,0,21.19,3.81,25,0,N''Tarjeta'',25,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bd173755-fd53-4f49-9a4b-9af4c031fabe'',N''B001-000033'',''68323aca-9a9a-488a-bc39-a57df633a6b1'',NULL,NULL,NULL,''2026-11-07T07:28:29.8006498'',NULL,199,0,168.64,30.36,199,0,N''Plin'',199,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c019464d-997f-4cee-8aa0-a663b238d6ca'',N''B001-000014'',''e2248d77-1e08-4753-b1a3-acef1f28220e'',NULL,NULL,NULL,''2026-09-11T07:28:29.8006498'',NULL,119.8,0,101.53,18.27,119.8,0,N''Yape'',119.8,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ccaa9ab6-8396-403a-8b50-ccf612ef70b8'',N''B001-000031'',''5c11bdfb-f1a8-4107-b501-c010bea64925'',NULL,NULL,NULL,''2026-11-01T07:28:29.8006498'',NULL,209,0,177.12,31.88,209,0,N''Transferencia'',209,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d42d9d3d-8920-4eb1-a87a-0a843d3ecf28'',N''B001-000015'',''095cacc2-2473-463d-a476-4b51daac0de7'',NULL,NULL,NULL,''2026-09-14T07:28:29.8006498'',NULL,249,5,206.78,37.22,244,0,N''Efectivo'',244,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d5dca5a9-1a58-42a9-adaa-1492c8221cc1'',N''B001-000050'',''e2248d77-1e08-4753-b1a3-acef1f28220e'',NULL,NULL,NULL,''2026-12-28T07:28:29.8006498'',''2027-01-12T07:28:29.8006498'',439.8,5,368.47,66.33,434.8,217.4,N''Efectivo'',217.4,0,N''Parcial'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e3d8dcb3-2b31-46e4-93fd-6c317aea4e77'',N''B001-000001'',''fc21d360-ed29-4d3f-be4b-38fd7e8b023c'',NULL,NULL,NULL,''2026-08-03T07:28:29.8006498'',NULL,209,5,172.88,31.12,204,0,N''Transferencia'',204,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e463be32-28bf-4bd7-83f2-962039c238ea'',N''B001-000021'',''68323aca-9a9a-488a-bc39-a57df633a6b1'',NULL,NULL,NULL,''2026-10-02T07:28:29.8006498'',NULL,119,0,100.85,18.15,119,0,N''Transferencia'',119,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e9cade9d-92ab-437c-a816-612acb11d66f'',N''B001-000009'',''68323aca-9a9a-488a-bc39-a57df633a6b1'',NULL,NULL,NULL,''2026-08-27T07:28:29.8006498'',NULL,55,0,46.61,8.39,55,0,N''Yape'',55,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ee5e0616-9d3c-44eb-8403-bd4a5cb433ff'',N''B001-000003'',''095cacc2-2473-463d-a476-4b51daac0de7'',NULL,NULL,NULL,''2026-08-09T07:28:29.8006498'',NULL,199,0,168.64,30.36,199,0,N''Plin'',199,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''efed5ceb-6726-4c39-b3fc-9fb4920b7788'',N''B001-000025'',''fc21d360-ed29-4d3f-be4b-38fd7e8b023c'',NULL,NULL,NULL,''2026-10-14T07:28:29.8006498'',NULL,139,0,117.8,21.2,139,0,N''Efectivo'',139,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f24ddc3d-8748-40e3-8f42-047d08ca7b1c'',N''B001-000030'',''2de54f18-e83a-46d0-9688-2f558233d6ed'',NULL,NULL,NULL,''2026-10-29T07:28:29.8006498'',''2026-11-13T07:28:29.8006498'',249,0,211.02,37.98,249,124.5,N''Efectivo'',124.5,0,N''Parcial'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f874e7e7-1cef-4887-b81d-8cbe2985f006'',N''B001-000005'',''03f835b8-abe4-47e3-b89a-89d4f1589e65'',NULL,NULL,NULL,''2026-08-15T07:28:29.8006498'',NULL,219.9,0,186.36,33.54,219.9,0,N''Efectivo'',219.9,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f8c00a09-5ae6-42cd-bcdd-36d3ec96ca3e'',N''B001-000024'',''0925a404-f04d-4cc4-b5bd-dab4da229528'',NULL,NULL,NULL,''2026-10-11T07:28:29.8006498'',NULL,55,0,46.61,8.39,55,0,N''Yape'',55,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fb9be34b-1af0-4ba2-afe0-260317ba8b22'',N''B001-000022'',''2d6b7bdc-e832-470b-85fa-b5f65f007235'',NULL,NULL,NULL,''2026-10-05T07:28:29.8006498'',NULL,109,5,88.14,15.86,104,0,N''Tarjeta'',104,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ff1a46e4-3d90-4521-bd3a-cd5e15347f20'',N''B001-000011'',''7a5eb5c7-b519-48ef-aa29-1721edb344e1'',NULL,NULL,NULL,''2026-09-02T07:28:29.8006498'',NULL,269,0,227.97,41.03,269,0,N''Transferencia'',269,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ff650228-971c-41ff-b24d-a008ef29c0b1'',N''B001-000002'',''e2248d77-1e08-4753-b1a3-acef1f28220e'',NULL,NULL,NULL,''2026-08-06T07:28:29.8006498'',NULL,538,0,455.93,82.07,538,0,N''Tarjeta'',538,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''83201965-526f-4aa8-a260-8ce981750fd6'',N''B001-000047'',''7a5eb5c7-b519-48ef-aa29-1721edb344e1'',NULL,NULL,''dfc5fd21-eb6f-4e5c-9594-917a5207d5cf'',''2026-12-19T07:28:29.8006498'',NULL,269,0,227.97,41.03,269,0,N''Tarjeta'',269,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8cbc1eb9-6777-4b57-af9b-b4b3c23f69ed'',N''B001-000042'',''2de54f18-e83a-46d0-9688-2f558233d6ed'',NULL,NULL,''b4a3e361-dc21-4d9c-a6e1-d01d1dcacf2c'',''2026-12-04T07:28:29.8006498'',NULL,25,0,21.19,3.81,25,0,N''Tarjeta'',25,0,N''Pagada'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [CuentaPorPagar] ([Id],[CompraId],[Vencimiento],[Total],[SaldoPendiente],[PagadaEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''4bf5da63-460b-4f25-a532-850549f13a5d'',''4a2e5a1a-da76-4270-ac8c-d97304599ff1'',''2026-12-20T07:28:29.8006498'',144,144,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8eb63120-3e1d-46ca-943c-f42342ced647'',''f77ee7b8-281e-4f2b-a7e4-fa6c17e99b38'',''2027-01-05T07:28:29.8006498'',234,117,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c634b451-7df9-489d-ba41-75cfe9e1b1b2'',''af8cd84f-64b9-4a6a-985d-2fc0c2d1f69a'',''2026-08-19T07:28:29.8006498'',2388,0,''2026-08-07T07:28:29.8006498'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ec67b92b-9ba3-42a4-bada-e9e383138bbf'',''bfdb65b6-cbd0-476c-b00f-eef742350fa0'',''2027-01-25T07:28:29.8006498'',48,48,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [CompraDetalle] ([Id],[CompraId],[NombreArticulo],[Tipo],[ProductoId],[MateriaPrimaId],[Cantidad],[CostoUnitario],[Total],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''0625f2f1-b080-4a98-aa2c-fbda3d5c8efc'',''f77ee7b8-281e-4f2b-a7e4-fa6c17e99b38'',N''Mousepad ATK Sky Pro'',N''Producto'',''a01c370f-15e2-4906-9be3-89d6432a305f'',NULL,6,39,234,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''144eefc3-03ee-4715-8a6d-4cfc4d34b804'',''0f817243-e6d2-49c1-bbf2-517ba1e14f9f'',N''Attack Shark R5 Ultra'',N''Producto'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',NULL,6,129,774,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1bb3f26a-0330-4c21-a488-8c9b22020c27'',''af8cd84f-64b9-4a6a-985d-2fc0c2d1f69a'',N''Logitech G Pro X Superlight 2'',N''Producto'',''eb069e2e-caed-452b-a273-4b7ad8718895'',NULL,6,398,2388,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1c30800d-b2d9-4b41-b5e2-103651fcb935'',''a098fb23-cda7-4e67-829b-34ce46ae7018'',N''Ajazz AK820 Max HE'',N''Producto'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',NULL,6,175,1050,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3a1d24cb-b48d-4c26-89a7-5435abf601b9'',''bfdb65b6-cbd0-476c-b00f-eef742350fa0'',N''Grips antideslizantes Superlight'',N''Producto'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',NULL,6,8,48,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''40cd20ed-3701-45cc-befc-fe08a233ed3b'',''4a2e5a1a-da76-4270-ac8c-d97304599ff1'',N''Mousepad Neo XL 90 × 40'',N''Producto'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',NULL,6,24,144,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''812b930b-b9c8-47f6-9624-90b0a9106c9c'',''d5109185-15a5-4af8-b3a7-2e01ae31a108'',N''Ajazz AK680 Max'',N''Producto'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',NULL,6,138,828,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9d609e78-9166-40c9-a241-1d452cf27e19'',''e824d33f-d6f2-4925-8e95-6d667c8fb0b8'',N''Film DTF'',N''MateriaPrima'',NULL,''1077144a-5702-4d93-b4a9-aac36c5f4af2'',10,10,100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b770fe2b-9939-4290-8f7f-c7f0f8dfe78d'',''e824d33f-d6f2-4925-8e95-6d667c8fb0b8'',N''Polvo termoadhesivo'',N''MateriaPrima'',NULL,''71b68f78-1a36-424a-b2cc-09c18747ff66'',150,0.05,7.5,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''dd14e111-cd14-4e7e-96d8-8e9390c55dec'',''3a1072aa-313f-4d23-b198-5cd0c613e8cf'',N''ATK 68 HE'',N''Producto'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',NULL,6,162,972,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e88a5e0f-61e3-4706-a865-4540e0a95429'',''e824d33f-d6f2-4925-8e95-6d667c8fb0b8'',N''Tinta DTF CMYK'',N''MateriaPrima'',NULL,''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',250,0.1,25,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f582c760-fb2e-4eed-a968-0039abd86551'',''c396090c-2700-4d69-8c97-91f89db11f0d'',N''ATK Phantom'',N''Producto'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',NULL,6,145,870,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [PedidoDetalle] ([Id],[PedidoId],[ProductoId],[Cantidad],[PrecioUnitario],[Total],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''0a2bc56a-b15e-4a55-8187-d206816da0b9'',''68a21e49-8dd4-448b-b7ec-20ede3ca09d7'',''e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',1,269,269,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''16fc4c0e-9729-460d-a4ed-376dc333c2c5'',''08f805eb-ca6b-4e25-bdb8-633fd4d8c36a'',''b3d12b76-e29f-479c-8b48-f1ab82776305'',1,139,139,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1b883bbf-b28c-4eb8-87ba-5bcab0c62f62'',''a4c3b458-768d-497d-86e9-319d5fbfdcc1'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',1,249,249,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1d7c8a97-98bc-4f8e-96d3-d2d0e49920b9'',''8de2d715-8d75-49cc-bab7-8a5247319198'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',1,59.9,59.9,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''218be766-afe5-4392-8e96-7fb559fc5f31'',''d164420a-edf5-40d0-9589-93f3252e7194'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',1,219.9,219.9,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3b8125b6-d591-46e5-abcf-74199411d722'',''6c2f875d-683c-4854-b685-a508f5ab097c'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',1,55,55,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''591eba68-2a1d-457c-a774-79056aea1b37'',''b4a3e361-dc21-4d9c-a6e1-d01d1dcacf2c'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',1,25,25,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''946a397a-0a76-48c9-a7ab-8de229288284'',''ec70e176-0700-4f0b-bf9f-2f8537aafcfd'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',1,199,199,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ad3644b7-6be4-477e-9cd5-f0f6c5980272'',''9fbb039b-4e58-430f-bae6-7356cf5937b9'',''eb069e2e-caed-452b-a273-4b7ad8718895'',1,549,549,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''be65327c-cfb4-48f0-99f4-3fce60528966'',''dfc5fd21-eb6f-4e5c-9594-917a5207d5cf'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',1,269,269,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ef2a6322-fa94-4fcb-a7aa-87d496ef1e3b'',''7ce7d9b4-45a9-4186-a119-efb9b45e7a4f'',''a01c370f-15e2-4906-9be3-89d6432a305f'',1,84,84,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fa1d20c5-cefe-45c9-912d-83769648428d'',''50339bd7-1171-4dc8-bc03-01ba7a4ea3b8'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',1,209,209,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Receta] ([Id],[Nombre],[ProductoId],[Rendimiento],[ManoObra],[CostosIndirectos],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''1beacf6d-e2af-4d5b-9dd3-3762b57a257d'',N''Estampado Polera DTF Arcade L'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',10,40,15,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2447b674-5b13-41ff-af24-f8b6fa02a041'',N''Estampado Polo DTF Neon L'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',10,40,15,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c44bd2f8-261d-44ec-a873-723b74911b62'',N''Estampado Polo DTF Dragón M'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',10,40,15,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d0b48ea2-c396-4ae3-9eff-0b8ecb3bd996'',N''Estampado Polera DTF Pixel M'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',10,40,15,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Cobro] ([Id],[VentaId],[PedidoId],[CuentaId],[Espacio],[Monto],[Metodo],[Fecha],[EsAnticipo],[AnuladoEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''62e7c7b9-b85e-4080-9130-4b20e135d74e'',''3104440e-857a-4c84-819b-04f5efd70ebd'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',84,N''Plin'',''2026-10-23T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9b5374eb-703b-4da9-a3f5-98b495678809'',''0a849591-6fec-4a15-800b-d993e5a15642'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',55,N''Yape'',''2026-11-25T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d593e073-cd7b-42b4-9cbf-f961d58862dd'',''b6d04964-93f4-4726-806a-a1046d2aea3b'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',269,N''Tarjeta'',''2026-09-20T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f9e44fe8-3294-48a2-967a-c6d0bf4160e3'',''5b9edffe-0039-4422-b387-8f0379b70606'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',119,N''Transferencia'',''2026-08-18T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''00d54316-8e02-467c-8b84-52a4f5beeca7'',NULL,''ec70e176-0700-4f0b-bf9f-2f8537aafcfd'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',30,N''Yape'',''2026-12-24T07:28:29.8006498'',1,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''041d7d7d-36a4-4d15-a891-02a298349ae1'',NULL,''50339bd7-1171-4dc8-bc03-01ba7a4ea3b8'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',30,N''Yape'',''2026-12-26T07:28:29.8006498'',1,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''07f2a719-6f6c-4a1e-819e-a42070ac8521'',''0a44f5c4-1bf3-4e5b-bfff-57718fb2ac94'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',538,N''Tarjeta'',''2026-11-04T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0e2a34c1-12da-408c-9681-00a12e9068bc'',''263dd4da-f651-47ff-ae39-c5748cfd6a94'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',84,N''Plin'',''2026-09-08T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''11923eba-99ac-40a1-9123-6a9b3a13fdf3'',''52332ff0-7a0c-41f1-ab3c-bb54db2325b0'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',119.8,N''Yape'',''2026-12-10T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''159cf904-5cf5-47e5-8caf-46e6a35d3212'',NULL,''6c2f875d-683c-4854-b685-a508f5ab097c'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',30,N''Yape'',''2026-12-26T07:28:29.8006498'',1,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''15b25858-dee6-4293-a4f9-056cfd7463ac'',''95b69380-ea8c-48b8-ac32-a2bfe84f5b05'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',109,N''Tarjeta'',''2026-08-21T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''16cff1e7-d2cd-4863-bde4-cd72cb7f814a'',''ff1a46e4-3d90-4521-bd3a-cd5e15347f20'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',269,N''Transferencia'',''2026-09-02T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''197f2f7a-e730-4522-a8ea-3837bf64827e'',''e9cade9d-92ab-437c-a816-612acb11d66f'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',55,N''Yape'',''2026-08-27T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1b725eec-3a95-4f96-98d1-6cb696017a87'',''698cb310-984b-4a5a-a854-fb366ff105f2'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',549,N''Yape'',''2026-09-26T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2095ae22-17c0-4b47-b1d7-4b85b1e138ef'',''1048fdac-d097-465f-8bed-91ce5c865838'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',118,N''Plin'',''2026-11-22T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''24cb96c3-a965-4f39-89c4-09fc7f7ca79d'',''9b3b1c61-de58-4b77-869a-ee8a49cf5a18'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',79,N''Plin'',''2026-12-07T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''254410ad-ad3c-41a7-8076-3200d157dc82'',''7af62c78-5f8d-49f6-89bc-6e2c02860630'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',439.8,N''Efectivo'',''2026-09-29T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2bcd8a65-de46-4bef-a204-a3af08d1ce70'',''d5dca5a9-1a58-42a9-adaa-1492c8221cc1'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',217.4,N''Efectivo'',''2026-12-28T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''47cbfb0f-defa-40b6-acd3-5f1131ca72d2'',''efed5ceb-6726-4c39-b3fc-9fb4920b7788'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',139,N''Efectivo'',''2026-10-14T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4c81f881-1fbc-418c-8e18-1ee7e51166ff'',''30e4a7a9-2c11-4765-93d6-581fbf96f0fc'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',114,N''Transferencia'',''2026-11-16T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''59a13eb3-094c-46ff-9d4e-b0abcd0618dd'',''6d2b6da6-dc66-4ad5-af00-c7c7b4d63256'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',54.9,N''Yape'',''2026-10-26T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5af6f1e6-6336-4a21-b6f6-20f7f3e9a48f'',''ff650228-971c-41ff-b24d-a008ef29c0b1'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',538,N''Tarjeta'',''2026-08-06T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5c4d803c-e4d4-4463-b4b9-2d251fc5f1c0'',''97f8a6e8-2e42-4102-99b9-47333a744e51'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',59,N''Plin'',''2026-10-08T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5d116ec0-2938-4de9-a877-ccb9e11c9843'',''e463be32-28bf-4bd7-83f2-962039c238ea'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',119,N''Transferencia'',''2026-10-02T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6488630c-cf56-4516-afdd-e73e819027bf'',''34b2f43e-91aa-4ec4-9f78-8bb2c2532d96'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',209,N''Transferencia'',''2026-12-16T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6af2c5a6-1824-4bb4-a6ca-e21725844b00'',''a85f6d45-aae4-4d75-bce7-25c3ca262c3b'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',99.5,N''Plin'',''2026-12-22T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7015c300-459f-406f-9e8f-cf9eb03c2c8f'',NULL,''9fbb039b-4e58-430f-bae6-7356cf5937b9'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',30,N''Yape'',''2026-12-23T07:28:29.8006498'',1,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''75a954e8-6c67-47b1-83cd-d1f10d54f0fc'',''93000d56-854c-4852-a14f-36d71ed1a291'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',549,N''Yape'',''2026-11-10T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''78418982-f3ff-485b-893e-9f745ddf5763'',''e3d8dcb3-2b31-46e4-93fd-6c317aea4e77'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',204,N''Transferencia'',''2026-08-03T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7d94a5f9-45b6-409d-84bc-bad5783cf6a2'',''bd173755-fd53-4f49-9a4b-9af4c031fabe'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',199,N''Plin'',''2026-11-07T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8dedfeea-a993-4d7f-b7da-cc86e75fe74f'',''f24ddc3d-8748-40e3-8f42-047d08ca7b1c'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',124.5,N''Efectivo'',''2026-10-29T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8f610a96-a8ea-403c-a0f9-26d24b0b6ac9'',''42859860-81a9-498f-bbf0-d816183fc7a7'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',549,N''Yape'',''2026-08-12T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9091de26-4706-4df4-9e30-b8e6030e0a1b'',''1396a267-1024-423b-8620-686a0d11f273'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',139,N''Efectivo'',''2026-11-28T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''92ab800b-ea81-409b-a78a-58be9553b226'',''ee5e0616-9d3c-44eb-8403-bd4a5cb433ff'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',199,N''Plin'',''2026-08-09T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''96d4e2b9-1d48-4101-91b0-d4d6c90d4f39'',''3ebe7ad2-9698-4c1b-8299-cf1ada8f5b58'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',549,N''Yape'',''2026-12-25T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''99e91726-073a-4af9-aeae-7bbd64ba61ed'',''bb635a19-46b7-477c-962f-819351433066'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',25,N''Tarjeta'',''2026-10-20T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9aae0e64-caf6-448c-b866-ee4b5fb60091'',''2072e456-eddf-4427-b263-be0973ee5282'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',113,N''Plin'',''2026-08-24T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9cd75c0d-3588-4f8c-a4e1-455abf0b4051'',''476dd69f-ce53-4a5a-be46-b7cbc100544d'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',109.95,N''Efectivo'',''2026-11-13T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a182fd0c-5f25-46b3-b02d-d12ee2f1612e'',''2957cad7-4832-4c66-be49-b01d2bfac86a'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',139,N''Efectivo'',''2026-08-30T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a2c63f22-3087-45ff-913e-20d4f631902a'',''ccaa9ab6-8396-403a-8b50-ccf612ef70b8'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',209,N''Transferencia'',''2026-11-01T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''af469dad-9dc8-4654-86a2-0498468746c3'',''47036ac5-0235-44ce-8ccd-81c0876f9722'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',134.5,N''Transferencia'',''2026-12-01T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bb0257cd-d69d-41f6-a596-add372169952'',''86c61ec0-2b2f-4f10-81d6-05e87bb4edfd'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',109,N''Tarjeta'',''2026-11-19T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bedb652f-747b-4543-bdf5-6e86876a3438'',NULL,''8de2d715-8d75-49cc-bab7-8a5247319198'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',30,N''Yape'',''2026-12-28T07:28:29.8006498'',1,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d2215cf2-a59f-4966-b1e0-8dc98b6380e9'',''f874e7e7-1cef-4887-b81d-8cbe2985f006'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',219.9,N''Efectivo'',''2026-08-15T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d280b73c-c678-4f97-8b24-74a0e34d0eb1'',''c019464d-997f-4cee-8aa0-a663b238d6ca'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',119.8,N''Yape'',''2026-09-11T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d5e20cdb-39e0-49c3-9b37-c55cc4da2584'',''286bd4dd-ad50-4e61-a782-e4da300a70b3'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',538,N''Transferencia'',''2026-10-17T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''dae7e377-db5d-496e-b75e-ca97a6f99d12'',''62a4ecd6-b00e-4ac6-8535-6f51a630e418'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',199,N''Plin'',''2026-09-23T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''dce015e4-3956-4164-88f6-08aabac2fea1'',''21177180-c684-4bc0-94ce-33dac98304d4'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',25,N''Tarjeta'',''2026-09-05T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''de0a9580-80ef-479c-a8c8-bf947421bd8a'',''66b5831a-c4ce-4edb-a9be-3d1dbe1cca7f'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',249,N''Efectivo'',''2026-12-13T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f322ba8b-78ff-49d2-8e50-de1930afb813'',''a7bee446-dcd9-4d61-9f93-1f38136e9bbc'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',209,N''Transferencia'',''2026-09-17T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f9d9394a-2476-4aba-b029-50c6c5ce56f0'',''f8c00a09-5ae6-42cd-bcdd-36d3ec96ca3e'',NULL,''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',55,N''Yape'',''2026-10-11T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fb12128e-d6a8-4598-807e-29efec4b6e99'',''fb9be34b-1af0-4ba2-afe0-260317ba8b22'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',104,N''Tarjeta'',''2026-10-05T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ff5debad-6ccd-44a4-a2c7-631460a8d526'',''d42d9d3d-8920-4eb1-a87a-0a843d3ecf28'',NULL,''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',244,N''Efectivo'',''2026-09-14T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''76250a38-cc69-441c-9067-f7f077765145'',''8cbc1eb9-6777-4b57-af9b-b4b3c23f69ed'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',25,N''Tarjeta'',''2026-12-04T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''971b4da3-7af3-4892-a359-f99fc6bd6f5a'',''83201965-526f-4aa8-a260-8ce981750fd6'',NULL,''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',269,N''Tarjeta'',''2026-12-19T07:28:29.8006498'',0,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [VentaDetalle] ([Id],[VentaId],[ProductoId],[Cantidad],[PrecioUnitario],[NombreProducto],[CostoUnitario],[Descuento],[Total],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''01ae9c1b-9815-4624-ba46-7d6b0495499c'',''ff650228-971c-41ff-b24d-a008ef29c0b1'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',2,269,NULL,175,0,538,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0e138c4b-4414-4548-8f8a-74032feb7bef'',''7af62c78-5f8d-49f6-89bc-6e2c02860630'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',2,219.9,NULL,145,0,439.8,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''14b02905-c523-4999-b429-4a0e2431a810'',''62a4ecd6-b00e-4ac6-8535-6f51a630e418'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',1,199,NULL,129,0,199,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''19e67c54-8dad-4849-af49-7dab6b1f8ea3'',''1396a267-1024-423b-8620-686a0d11f273'',''b3d12b76-e29f-479c-8b48-f1ab82776305'',1,139,NULL,76,0,139,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1ab86b5c-5e27-45c8-a062-84b43ab1906f'',''698cb310-984b-4a5a-a854-fb366ff105f2'',''eb069e2e-caed-452b-a273-4b7ad8718895'',1,549,NULL,398,0,549,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1b1f371b-ba47-40ad-9e99-9b8add296d90'',''6d2b6da6-dc66-4ad5-af00-c7c7b4d63256'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',1,59.9,NULL,24,5,54.9,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1fc2993e-fef5-46a7-8393-fd2a40151f96'',''97f8a6e8-2e42-4102-99b9-47333a744e51'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',1,59,NULL,26,0,59,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''28c2e63f-3224-4a1a-9078-65a9293076d5'',''47036ac5-0235-44ce-8ccd-81c0876f9722'',''e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',1,269,NULL,177,0,269,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2fa311e0-5087-4e6a-83ca-ee641d3da451'',''e9cade9d-92ab-437c-a816-612acb11d66f'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',1,55,NULL,26,0,55,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''32621852-a8fc-464b-8d25-689f5df411a2'',''c019464d-997f-4cee-8aa0-a663b238d6ca'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',2,59.9,NULL,24,0,119.8,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''32f5b0ef-491e-4d0c-87c3-d58d057a6bc2'',''d5dca5a9-1a58-42a9-adaa-1492c8221cc1'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',2,219.9,NULL,145,5,434.8,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3e9b88d1-27ee-4b2a-8284-c03d2417d2f6'',''e3d8dcb3-2b31-46e4-93fd-6c317aea4e77'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',1,209,NULL,138,5,204,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''401fec46-5228-441f-ac86-b95561c69a6a'',''86c61ec0-2b2f-4f10-81d6-05e87bb4edfd'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',1,109,NULL,52,0,109,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''406eb4c0-7201-409e-89b5-42597097c47b'',''66b5831a-c4ce-4edb-a9be-3d1dbe1cca7f'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',1,249,NULL,162,0,249,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''40edb1bd-4b3f-43db-a086-3d2ee23a132a'',''2072e456-eddf-4427-b263-be0973ee5282'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',2,59,NULL,26,5,113,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''428cea28-1917-4bb1-8568-e5bedee5d778'',''efed5ceb-6726-4c39-b3fc-9fb4920b7788'',''b3d12b76-e29f-479c-8b48-f1ab82776305'',1,139,NULL,76,0,139,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''42c94407-2aa8-4fc8-a5b8-c6417534e15d'',''ee5e0616-9d3c-44eb-8403-bd4a5cb433ff'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',1,199,NULL,129,0,199,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''45bc4033-9e67-4711-9ead-cc83beff424d'',''f24ddc3d-8748-40e3-8f42-047d08ca7b1c'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',1,249,NULL,162,0,249,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''465de2af-4a16-4094-b58c-f04410693a06'',''ccaa9ab6-8396-403a-8b50-ccf612ef70b8'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',1,209,NULL,138,0,209,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''54feec1e-b503-43ef-823f-9eb0a39c4fa3'',''ff1a46e4-3d90-4521-bd3a-cd5e15347f20'',''e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',1,269,NULL,177,0,269,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''57a28958-3d6b-4222-bfc9-460b8d6753fe'',''52332ff0-7a0c-41f1-ab3c-bb54db2325b0'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',2,59.9,NULL,24,0,119.8,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5b63d5cd-c362-47a4-bc92-821ff26a355a'',''3104440e-857a-4c84-819b-04f5efd70ebd'',''a01c370f-15e2-4906-9be3-89d6432a305f'',1,84,NULL,39,0,84,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''60d309ba-3b08-4e59-a623-bf178f222bce'',''bd173755-fd53-4f49-9a4b-9af4c031fabe'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',1,199,NULL,129,0,199,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''65223021-2097-415e-a136-f52b491ea319'',''9b3b1c61-de58-4b77-869a-ee8a49cf5a18'',''a01c370f-15e2-4906-9be3-89d6432a305f'',1,84,NULL,39,5,79,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6864da4b-d313-4f14-9792-a26670a6dd27'',''21177180-c684-4bc0-94ce-33dac98304d4'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',1,25,NULL,8,0,25,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7152f242-ae5c-476d-95dc-e3ed0999cc93'',''0a44f5c4-1bf3-4e5b-bfff-57718fb2ac94'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',2,269,NULL,175,0,538,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''716b2df9-ca5f-49af-8051-55dba2e861c1'',''30e4a7a9-2c11-4765-93d6-581fbf96f0fc'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',1,119,NULL,52,5,114,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7cbdb3ae-4bab-42ea-a59d-cba581f5e94c'',''fb9be34b-1af0-4ba2-afe0-260317ba8b22'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',1,109,NULL,52,5,104,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''85cd4468-a103-4ecf-a1df-4269bf08b958'',''5b9edffe-0039-4422-b387-8f0379b70606'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',1,119,NULL,52,0,119,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8669b727-d3d2-4916-807c-71de8911ad22'',''1048fdac-d097-465f-8bed-91ce5c865838'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',2,59,NULL,26,0,118,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''91276a8a-0403-4850-9cf7-cd519cdf9a11'',''42859860-81a9-498f-bbf0-d816183fc7a7'',''eb069e2e-caed-452b-a273-4b7ad8718895'',1,549,NULL,398,0,549,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''92276afd-c099-43c4-9198-f3be78f9354c'',''93000d56-854c-4852-a14f-36d71ed1a291'',''eb069e2e-caed-452b-a273-4b7ad8718895'',1,549,NULL,398,0,549,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''96f6625b-12fb-4120-a568-b783a8c60885'',''34b2f43e-91aa-4ec4-9f78-8bb2c2532d96'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',1,209,NULL,138,0,209,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9a68e239-dba1-43ba-ad25-a428526f3d5f'',''d42d9d3d-8920-4eb1-a87a-0a843d3ecf28'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',1,249,NULL,162,5,244,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9dfdd88c-8966-4997-a5e4-3a21ae033ed5'',''3ebe7ad2-9698-4c1b-8299-cf1ada8f5b58'',''eb069e2e-caed-452b-a273-4b7ad8718895'',1,549,NULL,398,0,549,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9f207f14-abc0-43f6-9dbb-06656227c199'',''263dd4da-f651-47ff-ae39-c5748cfd6a94'',''a01c370f-15e2-4906-9be3-89d6432a305f'',1,84,NULL,39,0,84,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a797a352-bd91-43a0-b9ed-76edaa9d5413'',''bb635a19-46b7-477c-962f-819351433066'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',1,25,NULL,8,0,25,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ae4fdc33-18da-4a16-bff4-4c2f1be506e3'',''95b69380-ea8c-48b8-ac32-a2bfe84f5b05'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',1,109,NULL,52,0,109,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''aec02482-b070-4815-9cad-9739c13751ea'',''286bd4dd-ad50-4e61-a782-e4da300a70b3'',''e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',2,269,NULL,177,0,538,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b339288d-579c-41cf-bb23-2c0541dfeb09'',''476dd69f-ce53-4a5a-be46-b7cbc100544d'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',1,219.9,NULL,145,0,219.9,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b60af136-9233-4a81-b6f3-3abd2b43e394'',''a85f6d45-aae4-4d75-bce7-25c3ca262c3b'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',1,199,NULL,129,0,199,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b6fa8035-d709-4a45-b3a4-056a2879b9b1'',''f874e7e7-1cef-4887-b81d-8cbe2985f006'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',1,219.9,NULL,145,0,219.9,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b8c03915-385d-4525-93f2-d6f0d4b26bbb'',''a7bee446-dcd9-4d61-9f93-1f38136e9bbc'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',1,209,NULL,138,0,209,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c725c1b3-dfe5-4f21-a975-03d19772a43a'',''0a849591-6fec-4a15-800b-d993e5a15642'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',1,55,NULL,26,0,55,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cb037b34-2999-4a1c-8ef1-83e8b7e3cdc8'',''e463be32-28bf-4bd7-83f2-962039c238ea'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',1,119,NULL,52,0,119,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cf896dd5-dba0-42df-bc42-c56ec5650a84'',''2957cad7-4832-4c66-be49-b01d2bfac86a'',''b3d12b76-e29f-479c-8b48-f1ab82776305'',1,139,NULL,76,0,139,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ef28c15b-3930-4b3e-ab3d-aff08c2531bf'',''f8c00a09-5ae6-42cd-bcdd-36d3ec96ca3e'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',1,55,NULL,26,0,55,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f632c9a7-177a-488b-8241-96b77cd23c82'',''b6d04964-93f4-4726-806a-a1046d2aea3b'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',1,269,NULL,175,0,269,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''49535311-413c-4ae4-a973-dc01a0ed1b82'',''8cbc1eb9-6777-4b57-af9b-b4b3c23f69ed'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',1,25,NULL,8,0,25,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a5884d60-2e5b-44f3-85de-e9c1f2f8aacc'',''83201965-526f-4aa8-a260-8ce981750fd6'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',1,269,NULL,175,0,269,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [PagoProveedor] ([Id],[CuentaPorPagarId],[CuentaId],[Espacio],[Fecha],[Monto],[AnuladoEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''b10f7221-a60b-4145-be8e-cee66529b8a5'',''8eb63120-3e1d-46ca-943c-f42342ced647'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',''2026-12-24T07:28:29.8006498'',117,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e4a23075-e678-4da7-8935-9c5b06ef516e'',''c634b451-7df9-489d-ba41-75cfe9e1b1b2'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',''2026-08-07T07:28:29.8006498'',2388,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [LoteProduccion] ([Id],[RecetaId],[ProductoId],[NombreReceta],[NombreProducto],[CostoMateriales],[ManoObra],[CostosIndirectos],[NumeroLotes],[UnidadesPlanificadas],[UnidadesObtenidas],[Desperdicio],[Motivo],[Responsable],[Fecha],[CostoTotal],[Situacion],[TerminadoEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''1bf46eae-5936-4457-8d00-e7844c523bd3'',''c44bd2f8-261d-44ec-a873-723b74911b62'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',N''Estampado Polo DTF Dragón M'',N''Polo DTF Dragón M'',205,40,15,1,10,10,0,NULL,N''Jesús Rivera'',''2026-09-01T07:28:29.8006498'',260,N''Terminado'',''2026-09-01T10:28:29.8006498'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2f9601f4-83b4-4ab4-adb6-83bffe6b3250'',''2447b674-5b13-41ff-af24-f8b6fa02a041'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',N''Estampado Polo DTF Neon L'',N''Polo DTF Neon L'',205,40,15,1,10,10,0,NULL,N''Jesús Rivera'',''2026-09-16T07:28:29.8006498'',260,N''Terminado'',''2026-09-16T10:28:29.8006498'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''36956a80-277d-46d6-811a-5a1ab6a48b8d'',''1beacf6d-e2af-4d5b-9dd3-3762b57a257d'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',N''Estampado Polera DTF Arcade L'',N''Polera DTF Arcade L'',465,40,15,1,10,10,0,NULL,N''Jesús Rivera'',''2026-10-16T07:28:29.8006498'',520,N''Terminado'',''2026-10-16T10:28:29.8006498'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b8808b88-8387-4416-9b11-cb95ffcae2bf'',''d0b48ea2-c396-4ae3-9eff-0b8ecb3bd996'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',N''Estampado Polera DTF Pixel M'',N''Polera DTF Pixel M'',465,40,15,1,10,9,1,N''Falla de adherencia'',N''Jesús Rivera'',''2026-10-01T07:28:29.8006498'',520,N''Terminado'',''2026-10-01T10:28:29.8006498'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [RecetaInsumo] ([Id],[RecetaId],[MateriaPrimaId],[Cantidad],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''1529c74d-ddb8-4d0c-bcc0-85316d7423fe'',''1beacf6d-e2af-4d5b-9dd3-3762b57a257d'',''71b68f78-1a36-424a-b2cc-09c18747ff66'',100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''24a78e65-4287-4cba-845d-0b3c70718b7e'',''2447b674-5b13-41ff-af24-f8b6fa02a041'',''1077144a-5702-4d93-b4a9-aac36c5f4af2'',3,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3deb0b74-8328-435c-a7ad-14288d2543b1'',''1beacf6d-e2af-4d5b-9dd3-3762b57a257d'',''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''41503175-b461-41de-a065-eedc566e1f97'',''1beacf6d-e2af-4d5b-9dd3-3762b57a257d'',''1077144a-5702-4d93-b4a9-aac36c5f4af2'',3,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''69fb561e-7b86-4acd-90f9-dfa234780ef3'',''d0b48ea2-c396-4ae3-9eff-0b8ecb3bd996'',''1077144a-5702-4d93-b4a9-aac36c5f4af2'',3,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''77dd4639-7f84-4665-9ef0-51f202a8c5fb'',''c44bd2f8-261d-44ec-a873-723b74911b62'',''71b68f78-1a36-424a-b2cc-09c18747ff66'',100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9bfb58eb-f806-4f66-aaef-72b8f8003332'',''d0b48ea2-c396-4ae3-9eff-0b8ecb3bd996'',''75649352-2f80-437a-97e1-b97b796aba6d'',10,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bf180437-72eb-4846-884d-e6b3d9c5a05f'',''2447b674-5b13-41ff-af24-f8b6fa02a041'',''d2e64567-d37a-4ccc-a995-1374e454ed11'',10,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c0db1494-aa49-455b-9fa5-b74bd93adea1'',''c44bd2f8-261d-44ec-a873-723b74911b62'',''d2e64567-d37a-4ccc-a995-1374e454ed11'',10,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cea7085c-0d43-41b1-b859-1f004ea5c885'',''1beacf6d-e2af-4d5b-9dd3-3762b57a257d'',''75649352-2f80-437a-97e1-b97b796aba6d'',10,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d21fd3d3-a0ae-4aa3-8c8a-fa6edaee98bd'',''2447b674-5b13-41ff-af24-f8b6fa02a041'',''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d7b61001-a611-42d5-bb8c-563dba43f9bd'',''d0b48ea2-c396-4ae3-9eff-0b8ecb3bd996'',''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d802b2a7-b56c-475d-8a7a-ed6f94ac1969'',''c44bd2f8-261d-44ec-a873-723b74911b62'',''1077144a-5702-4d93-b4a9-aac36c5f4af2'',3,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''dc8c8393-02ca-4605-9d33-efc3c5a4dd8b'',''2447b674-5b13-41ff-af24-f8b6fa02a041'',''71b68f78-1a36-424a-b2cc-09c18747ff66'',100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e3546698-862d-4b4e-987c-25603bbc7305'',''c44bd2f8-261d-44ec-a873-723b74911b62'',''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ede91456-a510-4bc7-9c0a-2b567b732d2d'',''d0b48ea2-c396-4ae3-9eff-0b8ecb3bd996'',''71b68f78-1a36-424a-b2cc-09c18747ff66'',100,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [Devolucion] ([Id],[VentaId],[ProductoId],[PedidoId],[Cantidad],[Monto],[Motivo],[CreditoAplicado],[Solucion],[ReingresarStock],[Situacion],[Fecha],[ResueltaEn],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''04bafd93-63e8-489b-b765-9c2beff1cf56'',NULL,NULL,''50339bd7-1171-4dc8-bc03-01ba7a4ea3b8'',0,30,N''Cancelación del pedido'',0,N''Reembolso'',0,N''Pendiente'',''2026-12-26T19:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0601388f-d413-429f-b481-3822f9595c47'',''3104440e-857a-4c84-819b-04f5efd70ebd'',''a01c370f-15e2-4906-9be3-89d6432a305f'',NULL,1,84,N''Cambio de modelo, empaque intacto'',0,N''Reembolso'',1,N''Aprobada'',''2026-10-24T07:28:29.8006498'',''2026-10-25T07:28:29.8006498'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9f93a8f3-2998-4a2d-a2fa-f3274e0cdab8'',''66b5831a-c4ce-4edb-a9be-3d1dbe1cca7f'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',NULL,1,249,N''Cambio de modelo, empaque intacto'',0,N''Reembolso'',1,N''EnRevision'',''2026-12-14T07:28:29.8006498'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bd6d0623-3666-42a6-9841-1314891cdeb7'',''1048fdac-d097-465f-8bed-91ce5c865838'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',NULL,1,59,N''Cambio de modelo, empaque intacto'',0,N''Reembolso'',1,N''Aprobada'',''2026-11-23T07:28:29.8006498'',''2026-11-24T07:28:29.8006498'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [MovimientoFinanciero] ([Id],[CuentaId],[Espacio],[Tipo],[Origen],[CategoriaFinancieraId],[CategoriaPersonalId],[Monto],[Descripcion],[Fecha],[SaldoResultante],[ComprobanteId],[Recurrente],[ProximaEjecucion],[AnuladoEn],[MovimientoOrigenId],[CobroId],[CompraId],[PagoProveedorId],[DevolucionId],[TransferenciaId],[IngresoPersonalId],[GastoPersonalId],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''17496f73-7d2a-4a50-a3fe-812925252c56'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''9238ac51-47dd-4454-bb41-7a3a426934d9'',NULL,1050,N''Alquiler Compuplaza'',''2026-12-01T05:00:00'',8620.5,NULL,1,''2027-01-01T05:00:00'',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1c1643ad-f49d-408e-8eb9-3afc98203aad'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''9238ac51-47dd-4454-bb41-7a3a426934d9'',NULL,1050,N''Alquiler Compuplaza'',''2026-09-01T05:00:00'',8927.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2dbbd75d-9411-40f4-bfe5-12942f3ec0d7'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''0ddafa85-b22c-4c99-bd52-b26ae4fc4faf'',NULL,95,N''Anuncios en Instagram'',''2026-10-01T05:00:00'',8742.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''32af5a88-2132-4988-8116-11a610f488e6'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''9238ac51-47dd-4454-bb41-7a3a426934d9'',NULL,1050,N''Alquiler Compuplaza'',''2026-10-01T05:00:00'',8837.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4860b341-020b-4fed-b448-cca5d69efc04'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''0ddafa85-b22c-4c99-bd52-b26ae4fc4faf'',NULL,95,N''Anuncios en Instagram'',''2026-12-01T05:00:00'',8525.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''63e7cdc9-1d6b-47d2-a386-6068443ff130'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''9238ac51-47dd-4454-bb41-7a3a426934d9'',NULL,1050,N''Alquiler Compuplaza'',''2026-08-01T05:00:00'',14935,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''79693128-72e2-4293-bc9c-6b785af8ec56'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''9238ac51-47dd-4454-bb41-7a3a426934d9'',NULL,1050,N''Alquiler Compuplaza'',''2026-11-01T05:00:00'',8537.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''997969c9-ae3d-4fec-9ea3-d53a4b855c68'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''0ddafa85-b22c-4c99-bd52-b26ae4fc4faf'',NULL,95,N''Anuncios en Instagram'',''2026-08-01T05:00:00'',14840,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9b708576-990a-475e-aae2-685078495e3d'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''9238ac51-47dd-4454-bb41-7a3a426934d9'',NULL,1050,N''Alquiler Compuplaza'',''2026-07-01T05:00:00'',16950,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ab129d9b-5b0b-4a22-917f-1c719b3bcfd3'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''0ddafa85-b22c-4c99-bd52-b26ae4fc4faf'',NULL,95,N''Anuncios en Instagram'',''2026-11-01T05:00:00'',8442.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c3caa4fb-dd91-4140-b636-c15639200569'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''0ddafa85-b22c-4c99-bd52-b26ae4fc4faf'',NULL,95,N''Anuncios en Instagram'',''2026-09-01T05:00:00'',8832.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f58feda9-b59d-4d48-87d8-ef20d91ae6be'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Manual'',''0ddafa85-b22c-4c99-bd52-b26ae4fc4faf'',NULL,95,N''Anuncios en Instagram'',''2026-07-01T05:00:00'',16855,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0246778d-0f3b-4b58-ad63-048ac1a8c03d'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''b32ba4f8-1196-4abb-b825-7cb309a2474a'',210,N''Servicios'',''2026-07-14T05:00:00'',3015,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''9e4da85e-1455-4d69-a52c-132533e74cc3'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''06dfd97f-6937-452d-8945-a8d038559238'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',1100,N''Vivienda'',''2026-10-08T05:00:00'',6633.3,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''5dcf4840-d9e8-47aa-89ae-0f15566fa33b'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0d0f1923-5cc5-4c25-9745-ddfa5ed02e20'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''b32ba4f8-1196-4abb-b825-7cb309a2474a'',210,N''Servicios'',''2026-11-14T05:00:00'',7311.4,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''3e072eb7-ef1a-42c5-a5f8-6ed7e6ea8985'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''10b20df2-22bd-416d-a799-1fe06434cb63'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',243,N''Compras personales'',''2026-09-20T05:00:00'',4882.3,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''7003b797-e3d4-48d7-bd41-a780e930c616'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1250b83c-8536-4a83-86db-3d197d6722e4'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Ingreso'',N''IngresoPersonal'',NULL,''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',3600,N''Sueldo por soporte técnico'',''2026-10-01T05:00:00'',8482.3,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''3d5ea352-84d8-414d-9dd7-93357ffc363a'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''19ecf297-4154-4703-8511-320f891c6c92'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',1100,N''Vivienda'',''2026-12-08T05:00:00'',8725.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''bb474f19-3dea-4838-9119-8489200c1309'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1c4b15b2-0948-470b-a5d1-a32a04ff423f'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Transferencia'',NULL,NULL,400,N''Retiro para ahorro'',''2026-12-23T07:28:29.8006498'',8941.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''0950a49f-d1d2-4e3d-a48b-6dd26fadac83'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''202b6662-52c1-4b53-9c98-dd5c3b5311ac'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''b32ba4f8-1196-4abb-b825-7cb309a2474a'',210,N''Servicios'',''2026-10-14T05:00:00'',6261.3,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''69b8fa3e-7e8c-4a23-b523-b17766800e33'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''277b0226-302d-471f-8907-dcefc19f4bcc'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',1100,N''Vivienda'',''2026-09-08T05:00:00'',5563.2,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''2398316c-7e61-4f7d-b09f-7038382a9f69'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''288b1163-e2a6-4a7c-bb72-65cd16072768'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''b32ba4f8-1196-4abb-b825-7cb309a2474a'',210,N''Servicios'',''2026-08-14T05:00:00'',4113.1,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''f4ee2ea9-17b8-4d63-bf75-a9e4619667cb'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2defa3f5-fcaf-4320-b97a-b593abe48c4c'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''09133635-5c7f-48a9-974f-d4216a1e0c21'',69.9,N''Suscripciones'',''2026-11-17T05:00:00'',7241.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''6fd1fc1b-7aca-498e-8236-73659bcbe529'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''30066214-d862-4d4c-92cf-a4fd7e03d7fe'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Compra'',''d02a6452-3de9-46bc-8343-201adbf745e1'',NULL,828,N''F001-000005'',''2026-08-17T07:28:29.8006498'',10741,NULL,0,NULL,NULL,NULL,NULL,''d5109185-15a5-4af8-b3a7-2e01ae31a108'',NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3342ea7a-aca5-4de2-986c-520c159d01c9'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',1100,N''Vivienda'',''2026-11-08T05:00:00'',7687.4,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''131919dc-c3f6-4ced-9d79-00272b0b42ed'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''342c06a4-dfce-4362-93ae-c1ccfbad9853'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''80df39e2-e40a-41f3-9963-98ceaddc31b4'',154,N''Entretenimiento'',''2026-08-11T05:00:00'',4323.1,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''ac7f2efd-6bf2-4df8-a71c-3e75694c1f21'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3a0c18ac-3c21-4845-a2f5-33067f35aca2'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',560,N''Comida'',''2026-07-02T05:00:00'',4640,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''2ab606f8-220e-4a91-8ad9-1ada88eb6c67'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4e345ba7-d46f-4bdd-a3b8-4b8677684602'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',173,N''Transporte'',''2026-09-05T05:00:00'',6663.2,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''22770c0c-567d-45ba-abf0-5cdeda309398'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''61922124-6368-43a0-a10c-75ff6adc48c8'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',1100,N''Vivienda'',''2026-08-08T05:00:00'',4477.1,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''4e6cd51e-c188-4910-bf7a-067ee00aab31'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6682d980-4ce4-4fc6-be4b-21993abe3f45'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',568,N''Comida'',''2026-09-02T05:00:00'',6836.2,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''f0013dda-8bd3-4240-a636-e9f96c369481'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6934f54e-5714-435b-b19a-509def074d4d'',''cbbfb84f-65ea-4c04-a323-794a3d93f0fd'',N''Personal'',N''Ingreso'',N''Transferencia'',NULL,NULL,400,N''Retiro para ahorro'',''2026-12-23T07:28:29.8006498'',2800,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''0950a49f-d1d2-4e3d-a48b-6dd26fadac83'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6a7a8c9b-bf2a-4a1c-8a3e-81ff6cb58862'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Compra'',''d02a6452-3de9-46bc-8343-201adbf745e1'',NULL,870,N''F001-000001'',''2026-07-31T07:28:29.8006498'',15985,NULL,0,NULL,NULL,NULL,NULL,''c396090c-2700-4d69-8c97-91f89db11f0d'',NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6f5d64cb-b361-4eeb-ab6b-25ae348aadfb'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',165,N''Transporte'',''2026-07-05T05:00:00'',4475,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''6b75cd9a-bc0a-4e98-b161-20f5c1023efa'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7084acae-4630-49a6-a968-f9b0d8e2f160'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''80df39e2-e40a-41f3-9963-98ceaddc31b4'',150,N''Entretenimiento'',''2026-07-11T05:00:00'',3225,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''63cad223-e7c8-4911-9ea9-c4ec329a7eb0'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''70e4565c-c6ef-46c5-a700-0424a84bc52b'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',185,N''Transporte'',''2026-12-05T05:00:00'',9825.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''595e760d-1607-42b0-a82a-c83bdf20abcb'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''73b89d8c-3a87-404d-85a0-d37b88995137'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''80df39e2-e40a-41f3-9963-98ceaddc31b4'',162,N''Entretenimiento'',''2026-10-11T05:00:00'',6471.3,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''712aba6b-8e93-4200-a72c-e22807142f57'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7550ef80-f8d0-462c-8f0e-5ab5379b6dc5'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,119,N''Venta B001-000006'',''2026-08-18T07:28:29.8006498'',10860,NULL,0,NULL,NULL,NULL,''f9e44fe8-3294-48a2-967a-c6d0bf4160e3'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8522fbaf-2242-40a6-bb17-ae5aa1c56ed6'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''80df39e2-e40a-41f3-9963-98ceaddc31b4'',166,N''Entretenimiento'',''2026-11-11T05:00:00'',7521.4,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''b4516171-f51e-4c06-8007-0c847e6c6303'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8803349e-c9a4-4ce0-86dc-eac39dc4bcaa'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,269,N''Venta B001-000017'',''2026-09-20T07:28:29.8006498'',9688.5,NULL,0,NULL,NULL,NULL,''d593e073-cd7b-42b4-9cbf-f961d58862dd'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8dcb543f-1cea-4989-9587-b40de16adfab'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''80df39e2-e40a-41f3-9963-98ceaddc31b4'',170,N''Entretenimiento'',''2026-12-11T05:00:00'',8555.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''f7e183a1-cdfb-4882-a216-ddb305bdef4e'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''94256457-1de2-473d-b55b-8f4fe3909d7b'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''bb313d1d-6a9e-46d0-a341-c85c61aacd00'',1100,N''Vivienda'',''2026-07-08T05:00:00'',3375,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''7995a52b-b5fb-44ff-8b83-2821b91fada4'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''963037e9-5eb2-4840-b31f-7d82bcab2bb9'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',181,N''Transporte'',''2026-11-05T05:00:00'',8787.4,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''36319b8c-fed8-4354-afaa-e13ef5946469'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''994c41bc-93dc-48ad-af4c-1a2704c1785a'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Compra'',''d02a6452-3de9-46bc-8343-201adbf745e1'',NULL,1050,N''F001-000004'',''2026-08-13T07:28:29.8006498'',11569,NULL,0,NULL,NULL,NULL,NULL,''a098fb23-cda7-4e67-829b-34ce46ae7018'',NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9ab5ef83-729c-4ecc-b2d3-86002184c8e6'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Compra'',''d02a6452-3de9-46bc-8343-201adbf745e1'',NULL,132.5,N''DTF1-000016'',''2026-08-22T07:28:29.8006498'',10836.5,NULL,0,NULL,NULL,NULL,NULL,''e824d33f-d6f2-4925-8e95-6d667c8fb0b8'',NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a6668b79-9155-408f-838b-a6b1070075ca'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Compra'',''d02a6452-3de9-46bc-8343-201adbf745e1'',NULL,774,N''F001-000003'',''2026-08-09T07:28:29.8006498'',12420,NULL,0,NULL,NULL,NULL,NULL,''0f817243-e6d2-49c1-bbf2-517ba1e14f9f'',NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''aa9b0593-1b3a-4294-92ec-aa9abd838f53'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''09133635-5c7f-48a9-974f-d4216a1e0c21'',69.9,N''Suscripciones'',''2026-12-17T05:00:00'',8275.6,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''124de21b-596b-4a3a-97cd-183171ab2b1b'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ac4892b2-fb94-4c92-992b-bccc4d26e700'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Ingreso'',N''IngresoPersonal'',NULL,''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',3600,N''Sueldo por soporte técnico'',''2026-11-01T05:00:00'',9544.4,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''e45fcba7-7e93-454a-b6ab-b91e0ccc9510'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''aedfa502-079c-4cc6-a699-c49943e63af4'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',235,N''Compras personales'',''2026-07-20T05:00:00'',2710.1,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''e207d897-57bc-4cb3-bb31-1ca8a383633b'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''afe556e2-ac87-40db-b195-20c9e4d728d9'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',572,N''Comida'',''2026-10-02T05:00:00'',7910.3,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''4b42d952-208b-4876-83d7-473e6685cd7f'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b55cefcf-a827-415c-96fe-1dc39759d0a5'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''b32ba4f8-1196-4abb-b825-7cb309a2474a'',210,N''Servicios'',''2026-12-14T05:00:00'',8345.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''205e588d-4f79-4749-9644-3da2d3820429'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c28312a8-243e-4582-b53e-085d44aa3852'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',169,N''Transporte'',''2026-08-05T05:00:00'',5577.1,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''02cb46a1-7dc0-48c8-8b0f-a39aec8acaf3'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c347c9d1-6e65-4c5e-95cd-60cf867716b6'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''09133635-5c7f-48a9-974f-d4216a1e0c21'',69.9,N''Suscripciones'',''2026-07-17T05:00:00'',2945.1,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''27fb3959-2ab6-4aa4-83d9-e36a8fb51a57'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c461c5e1-1e7c-4afc-8bef-52f6547a4a28'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',576,N''Comida'',''2026-11-02T05:00:00'',8968.4,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''2c714e19-c45b-420c-96ac-9b08ac026b60'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c732e66e-fd68-46b6-9492-5b42329a67b3'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',255,N''Compras personales'',''2026-12-20T05:00:00'',8020.6,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''6703809e-bfdc-45c9-b0b7-17ae389b482c'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c7aca916-51b2-424b-993b-81ae90292363'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,55,N''Venta B001-000039'',''2026-11-25T07:28:29.8006498'',2836.7,NULL,0,NULL,NULL,NULL,''9b5374eb-703b-4da9-a3f5-98b495678809'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''cc5c7e80-bc07-4055-a560-a642c943c7c2'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,84,N''Venta B001-000028'',''2026-10-23T07:28:29.8006498'',9671.5,NULL,0,NULL,NULL,NULL,''62e7c7b9-b85e-4080-9130-4b20e135d74e'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d16d0ea0-2b94-425e-a49d-94fcbdadadee'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''09133635-5c7f-48a9-974f-d4216a1e0c21'',69.9,N''Suscripciones'',''2026-10-17T05:00:00'',6191.4,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''2c7a55fd-6dd6-4a8c-a671-9c6a8c56011b'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d42fbfdf-1539-433b-a7a3-b6fab9356d9b'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',564,N''Comida'',''2026-08-02T05:00:00'',5746.1,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''ea108fd0-cacb-4fae-9a47-a71b90b95843'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''dc92f011-40bc-4ee7-b658-bfd9f35a469f'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',247,N''Compras personales'',''2026-10-20T05:00:00'',5944.4,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''900e6518-3134-413a-ad02-854a41560ec8'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e0141b0a-6cac-4806-8fbc-3d8407295f9b'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',239,N''Compras personales'',''2026-08-20T05:00:00'',3804.2,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''3e31fd0f-5b8c-492e-bc59-c41a5bd8b12e'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e3dff9eb-8ace-428f-9fdb-9c5703119f27'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Ingreso'',N''IngresoPersonal'',NULL,''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',3600,N''Sueldo por soporte técnico'',''2026-12-01T05:00:00'',10590.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''6e7e5bff-c587-490c-9e0c-c19111764c6f'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e6ed1860-56da-4dd9-bb44-9e3f0968738a'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''b32ba4f8-1196-4abb-b825-7cb309a2474a'',210,N''Servicios'',''2026-09-14T05:00:00'',5195.2,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''95c3929e-83b5-4e3e-8dd6-ad390328d6dc'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e8dc887d-819e-4651-abc6-5f3d187e8585'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''09133635-5c7f-48a9-974f-d4216a1e0c21'',69.9,N''Suscripciones'',''2026-09-17T05:00:00'',5125.3,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''48f28e7b-7502-4521-a877-72f32aebd662'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ec6f5970-0e5f-4e5b-a9bb-778a243f60a1'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Ingreso'',N''IngresoPersonal'',NULL,''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',3600,N''Sueldo por soporte técnico'',''2026-08-01T05:00:00'',6310.1,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''e40a5736-8753-45bb-bc23-75327b2eddb9'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f0edec2a-34f1-4002-903f-8c840437f504'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''09133635-5c7f-48a9-974f-d4216a1e0c21'',69.9,N''Suscripciones'',''2026-08-17T05:00:00'',4043.2,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''6897c069-74cf-4057-9954-252d586b12b4'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f16938ca-6cdf-446b-b310-776a23649111'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''ad1ac6a0-da5f-47d7-a2d9-2053de332cf2'',177,N''Transporte'',''2026-10-05T05:00:00'',7733.3,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''8cac8fb7-bef1-4023-b80d-92a6f1af3dcf'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f44cfa97-565d-4530-b7bc-eee4d3d2184f'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''c1f9b0fe-915f-462d-8df1-1b7fef3a2327'',580,N''Comida'',''2026-12-02T05:00:00'',10010.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''ca64f59f-6146-4ede-a73b-ee8faefc40d4'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f473dff8-c0e0-49a7-9ac0-6cc3edb8a35d'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Ingreso'',N''IngresoPersonal'',NULL,''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',3600,N''Sueldo por soporte técnico'',''2026-09-01T05:00:00'',7404.2,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''73c53cf6-b2a9-4f8a-80dc-7e57b3bf15ae'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f747092e-4edf-43c9-a368-d4e6096958ef'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''56ca9700-5926-4cd0-8a7e-37ad8a2a18db'',251,N''Compras personales'',''2026-11-20T05:00:00'',6990.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''5a48d1bc-62f9-42be-95f5-65ff29ebce8f'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f7e1fbfc-8fae-48c5-b86d-58956e48462b'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Compra'',''d02a6452-3de9-46bc-8343-201adbf745e1'',NULL,972,N''F001-000006'',''2026-08-23T07:28:29.8006498'',9864.5,NULL,0,NULL,NULL,NULL,NULL,''3a1072aa-313f-4d23-b198-5cd0c613e8cf'',NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fb7ba946-a84f-4ec8-8a36-46c985924873'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Ingreso'',N''IngresoPersonal'',NULL,''fb75ee8a-aaae-4ed0-bf08-6130b8bb674f'',3600,N''Sueldo por soporte técnico'',''2026-07-01T05:00:00'',5200,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''13174324-5a5b-4410-83ac-de6e0e450745'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fd3f1281-10d5-4b6d-95fd-368492f35852'',''ec0fc23a-bb3c-4382-81c8-4e85d1e19c96'',N''Personal'',N''Egreso'',N''GastoPersonal'',NULL,''80df39e2-e40a-41f3-9963-98ceaddc31b4'',158,N''Entretenimiento'',''2026-09-11T05:00:00'',5405.2,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,''e301b40a-06c1-4f34-ae64-73b7e6c65fda'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0c54a3a4-9c94-4646-80e9-e47a867ab0ad'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,55,N''Venta B001-000009'',''2026-08-27T07:28:29.8006498'',1454,NULL,0,NULL,NULL,NULL,''197f2f7a-e730-4522-a8ea-3837bf64827e'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''15de53df-3c8e-4a99-b3d5-18443ac707ec'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,249,N''Venta B001-000045'',''2026-12-13T07:28:29.8006498'',3004.15,NULL,0,NULL,NULL,NULL,''de0a9580-80ef-479c-a8c8-bf947421bd8a'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''16837214-bbe0-42e7-afc8-9a6763a64544'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,113,N''Venta B001-000008'',''2026-08-24T07:28:29.8006498'',9977.5,NULL,0,NULL,NULL,NULL,''9aae0e64-caf6-448c-b866-ee4b5fb60091'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''19d38693-83b1-4118-9429-c739ea981547'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,134.5,N''Venta B001-000041'',''2026-12-01T07:28:29.8006498'',8660,NULL,0,NULL,NULL,NULL,''af469dad-9dc8-4654-86a2-0498468746c3'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''23475978-8a83-444d-a6ed-50d5b5f318a8'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,269,N''Venta B001-000011'',''2026-09-02T07:28:29.8006498'',9101.5,NULL,0,NULL,NULL,NULL,''16cff1e7-d2cd-4863-bde4-cd72cb7f814a'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2bdf2a28-65a3-4d7d-a232-9ae37587c764'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,30,N''Anticipo P-0002'',''2026-12-23T07:28:29.8006498'',2986.5,NULL,0,NULL,NULL,NULL,''7015c300-459f-406f-9e8f-cf9eb03c2c8f'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3882988a-8d7e-4977-b3e6-99894fc6648d'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,549,N''Venta B001-000004'',''2026-08-12T07:28:29.8006498'',1399,NULL,0,NULL,NULL,NULL,''8f610a96-a8ea-403c-a0f9-26d24b0b6ac9'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3a7f5fbd-791e-4133-960b-02b2b12a1095'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,104,N''Venta B001-000022'',''2026-10-05T07:28:29.8006498'',8965.5,NULL,0,NULL,NULL,NULL,''fb12128e-d6a8-4598-807e-29efec4b6e99'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3ecde5e6-a7ec-4d11-ab53-26e68b1538c5'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,549,N''Venta B001-000049'',''2026-12-25T07:28:29.8006498'',3565.5,NULL,0,NULL,NULL,NULL,''96d4e2b9-1d48-4101-91b0-d4d6c90d4f39'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''43231b5b-e830-4c65-af9d-ee876fb170de'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,84,N''Venta B001-000013'',''2026-09-08T07:28:29.8006498'',9210.5,NULL,0,NULL,NULL,NULL,''0e2a34c1-12da-408c-9681-00a12e9068bc'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''43a3a046-2cf0-48cf-af81-0c2fcd24e79b'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,139,N''Venta B001-000025'',''2026-10-14T07:28:29.8006498'',2381.7,NULL,0,NULL,NULL,NULL,''47cbfb0f-defa-40b6-acd3-5f1131ca72d2'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4c102c8e-2b03-45b5-a2f6-a82489005cdb'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,549,N''Venta B001-000034'',''2026-11-10T07:28:29.8006498'',2781.7,NULL,0,NULL,NULL,NULL,''75a954e8-6c67-47b1-83cd-d1f10d54f0fc'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4d624e1c-b87c-4fc8-abb8-57be52a0915d'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,549,N''Venta B001-000019'',''2026-09-26T07:28:29.8006498'',2122.8,NULL,0,NULL,NULL,NULL,''1b725eec-3a95-4f96-98d1-6cb696017a87'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''50a848e6-1b3a-410e-bfcb-1126af22b705'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,209,N''Venta B001-000031'',''2026-11-01T07:28:29.8006498'',8651.5,NULL,0,NULL,NULL,NULL,''a2c63f22-3087-45ff-913e-20d4f631902a'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''56aa9713-2827-4477-bafa-17b50c1a18ce'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,124.5,N''Venta B001-000030'',''2026-10-29T07:28:29.8006498'',2506.2,NULL,0,NULL,NULL,NULL,''8dedfeea-a993-4d7f-b7da-cc86e75fe74f'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5d764dfd-7320-43c1-bfa7-7758185d6f10'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,119,N''Venta B001-000021'',''2026-10-02T07:28:29.8006498'',8861.5,NULL,0,NULL,NULL,NULL,''5d116ec0-2938-4de9-a877-ccb9e11c9843'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5ee227dd-05db-4c6b-b008-14b132ce1ba2'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,244,N''Venta B001-000015'',''2026-09-14T07:28:29.8006498'',1802.9,NULL,0,NULL,NULL,NULL,''ff5debad-6ccd-44a4-a2c7-631460a8d526'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''67797fbb-b569-4bae-aa69-fd8206beb9e0'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,114,N''Venta B001-000036'',''2026-11-16T07:28:29.8006498'',9502.5,NULL,0,NULL,NULL,NULL,''4c81f881-1fbc-418c-8e18-1ee7e51166ff'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''67d83198-9a6e-43e8-9807-66584e941468'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,139,N''Venta B001-000010'',''2026-08-30T07:28:29.8006498'',1558.9,NULL,0,NULL,NULL,NULL,''a182fd0c-5f25-46b3-b02d-d12ee2f1612e'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6e2ccc62-2bf1-4eaf-8248-c597029c550e'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,55,N''Venta B001-000024'',''2026-10-11T07:28:29.8006498'',2177.8,NULL,0,NULL,NULL,NULL,''f9d9394a-2476-4aba-b029-50c6c5ce56f0'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''80857f7c-ba9f-477b-994a-f97ab1f0b70b'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,99.5,N''Venta B001-000048'',''2026-12-22T07:28:29.8006498'',9341.5,NULL,0,NULL,NULL,NULL,''6af2c5a6-1824-4bb4-a6ca-e21725844b00'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''808ee20d-e4f5-42b1-a0cc-151248614cfb'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,209,N''Venta B001-000016'',''2026-09-17T07:28:29.8006498'',9419.5,NULL,0,NULL,NULL,NULL,''f322ba8b-78ff-49d2-8e50-de1930afb813'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8aa3a4f4-4f92-491c-ace8-6948b238fc19'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,30,N''Anticipo P-0007'',''2026-12-28T07:28:29.8006498'',3655.5,NULL,0,NULL,NULL,NULL,''bedb652f-747b-4543-bdf5-6e86876a3438'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8b280bbb-1e83-4dc0-8989-1a957f6c1796'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,217.4,N''Venta B001-000050'',''2026-12-28T07:28:29.8006498'',3221.55,NULL,0,NULL,NULL,NULL,''2bcd8a65-de46-4bef-a204-a3af08d1ce70'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''970cbf47-3115-4bad-acae-c4b0b3df5576'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,59,N''Venta B001-000023'',''2026-10-08T07:28:29.8006498'',9024.5,NULL,0,NULL,NULL,NULL,''5c4d803c-e4d4-4463-b4b9-2d251fc5f1c0'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''991c2e45-6d87-4953-8cfd-e2dc29d67309'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,79,N''Venta B001-000043'',''2026-12-07T07:28:29.8006498'',8764,NULL,0,NULL,NULL,NULL,''24cb96c3-a965-4f39-89c4-09fc7f7ca79d'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a3b4e7bc-e868-4e9a-a63a-bdf3867afdb2'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,439.8,N''Venta B001-000020'',''2026-09-29T07:28:29.8006498'',2242.7,NULL,0,NULL,NULL,NULL,''254410ad-ad3c-41a7-8076-3200d157dc82'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a98defca-97bf-47f9-8852-2ab6d640a085'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,25,N''Venta B001-000027'',''2026-10-20T07:28:29.8006498'',9587.5,NULL,0,NULL,NULL,NULL,''99e91726-073a-4af9-aeae-7bbd64ba61ed'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''abac92f0-56e2-443f-ba62-b2f8512c33a6'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,199,N''Venta B001-000003'',''2026-08-09T07:28:29.8006498'',12619,NULL,0,NULL,NULL,NULL,''92ab800b-ea81-409b-a78a-58be9553b226'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''abe33eab-a39b-4b2f-8e7d-9938bcf902be'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,54.9,N''Venta B001-000029'',''2026-10-26T07:28:29.8006498'',2232.7,NULL,0,NULL,NULL,NULL,''59a13eb3-094c-46ff-9d4e-b0abcd0618dd'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''adf6470e-72d4-4078-8aec-9b13c254aeeb'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,538,N''Venta B001-000026'',''2026-10-17T07:28:29.8006498'',9562.5,NULL,0,NULL,NULL,NULL,''d5e20cdb-39e0-49c3-9b37-c55cc4da2584'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bca5bb44-feb7-4ef1-8cff-2373cf3b3464'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,538,N''Venta B001-000032'',''2026-11-04T07:28:29.8006498'',9189.5,NULL,0,NULL,NULL,NULL,''07f2a719-6f6c-4a1e-819e-a42070ac8521'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c02d82e0-793f-4fff-821a-8804ea93067f'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,25,N''Venta B001-000012'',''2026-09-05T07:28:29.8006498'',9126.5,NULL,0,NULL,NULL,NULL,''dce015e4-3956-4164-88f6-08aabac2fea1'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c18098c5-7a3a-41de-af87-c8ed0492d2ee'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,109,N''Venta B001-000007'',''2026-08-21T07:28:29.8006498'',10969,NULL,0,NULL,NULL,NULL,''15b25858-dee6-4293-a4f9-056cfd7463ac'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c3087434-9d55-4f3b-8a48-2241802ce54a'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,109,N''Venta B001-000037'',''2026-11-19T07:28:29.8006498'',9611.5,NULL,0,NULL,NULL,NULL,''bb0257cd-d69d-41f6-a596-add372169952'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c6773af5-30a8-4392-a541-984341601e57'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,109.95,N''Venta B001-000035'',''2026-11-13T07:28:29.8006498'',2616.15,NULL,0,NULL,NULL,NULL,''9cd75c0d-3588-4f8c-a4e1-455abf0b4051'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ca4492da-b816-4e99-9603-a115f784e7f6'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,139,N''Venta B001-000040'',''2026-11-28T07:28:29.8006498'',2755.15,NULL,0,NULL,NULL,NULL,''9091de26-4706-4df4-9e30-b8e6030e0a1b'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ce942224-ee2d-435e-81db-d8cfaed7c11d'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,119.8,N''Venta B001-000014'',''2026-09-11T07:28:29.8006498'',1573.8,NULL,0,NULL,NULL,NULL,''d280b73c-c678-4f97-8b24-74a0e34d0eb1'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d5375d36-4615-4316-bb58-9582523dd679'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,30,N''Anticipo P-0003'',''2026-12-24T07:28:29.8006498'',3016.5,NULL,0,NULL,NULL,NULL,''00d54316-8e02-467c-8b84-52a4f5beeca7'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d742bfe2-0707-4dca-89be-3ed45c9d8d60'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,199,N''Venta B001-000033'',''2026-11-07T07:28:29.8006498'',9388.5,NULL,0,NULL,NULL,NULL,''7d94a5f9-45b6-409d-84bc-bad5783cf6a2'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e41993a1-41c4-4d80-803f-aefb736a3cfe'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,119.8,N''Venta B001-000044'',''2026-12-10T07:28:29.8006498'',2956.5,NULL,0,NULL,NULL,NULL,''11923eba-99ac-40a1-9123-6a9b3a13fdf3'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e49da83b-12c7-4a04-b3c5-c75b1a2baa81'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,204,N''Venta B001-000001'',''2026-08-03T07:28:29.8006498'',15044,NULL,0,NULL,NULL,NULL,''78418982-f3ff-485b-893e-9f745ddf5763'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e60cc5af-d7ea-4a53-8c62-0d1de0c767fc'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,30,N''Anticipo P-0005'',''2026-12-26T07:28:29.8006498'',3595.5,NULL,0,NULL,NULL,NULL,''041d7d7d-36a4-4d15-a891-02a298349ae1'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''eadd93c9-d693-4a77-9b2a-71e7a3ea5bbc'',''f1d5020f-5f2c-4657-bd77-515cbc0c9c31'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,30,N''Anticipo P-0012'',''2026-12-26T07:28:29.8006498'',3625.5,NULL,0,NULL,NULL,NULL,''159cf904-5cf5-47e5-8caf-46e6a35d3212'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ef6a4bfd-0a3e-47c8-8b47-b66af1d4b2ed'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,118,N''Venta B001-000038'',''2026-11-22T07:28:29.8006498'',9729.5,NULL,0,NULL,NULL,NULL,''2095ae22-17c0-4b47-b1d7-4b85b1e138ef'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f771c4ff-73ee-48b0-a6d9-8e2758d816cd'',''139038b6-3067-445a-aec5-325e6ea21ea6'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,219.9,N''Venta B001-000005'',''2026-08-15T07:28:29.8006498'',1419.9,NULL,0,NULL,NULL,NULL,''d2215cf2-a59f-4966-b1e0-8dc98b6380e9'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''f9075b7c-5dcc-47ee-92df-e262f5ec4123'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,209,N''Venta B001-000046'',''2026-12-16T07:28:29.8006498'',8973,NULL,0,NULL,NULL,NULL,''6488630c-cf56-4516-afdd-e73e819027bf'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fe03b7e5-ea67-44c2-a8fa-50403a411ea0'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,199,N''Venta B001-000018'',''2026-09-23T07:28:29.8006498'',9887.5,NULL,0,NULL,NULL,NULL,''dae7e377-db5d-496e-b75e-ca97a6f99d12'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ff60b9b7-8463-4c2f-8b7f-880732b2d086'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,538,N''Venta B001-000002'',''2026-08-06T07:28:29.8006498'',15582,NULL,0,NULL,NULL,NULL,''5af6f1e6-6336-4a21-b6f6-20f7f3e9a48f'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''38e9d87a-f5a4-42e0-8355-1cc432cf0ac8'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''PagoProveedor'',''d02a6452-3de9-46bc-8343-201adbf745e1'',NULL,117,N''Pago de F001-000008'',''2026-12-24T07:28:29.8006498'',8824.5,NULL,0,NULL,NULL,NULL,NULL,NULL,''b10f7221-a60b-4145-be8e-cee66529b8a5'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''390eb9b6-d9be-450f-abd3-9bc113ac2de3'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Devolucion'',''5b33e367-1363-419e-9aeb-76f517bdb6d7'',NULL,84,N''Reembolso B001-000028'',''2026-10-25T07:28:29.8006498'',9587.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,''0601388f-d413-429f-b481-3822f9595c47'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4d780fd4-b86a-4854-9c60-6ed866f6ea52'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''PagoProveedor'',''d02a6452-3de9-46bc-8343-201adbf745e1'',NULL,2388,N''Pago de F001-000002'',''2026-08-07T07:28:29.8006498'',13194,NULL,0,NULL,NULL,NULL,NULL,NULL,''e4a23075-e678-4da7-8935-9c5b06ef516e'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8d6e8b61-fc4d-4e3d-bcd0-74db366e9f24'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,269,N''Venta B001-000047'',''2026-12-19T07:28:29.8006498'',9242,NULL,0,NULL,NULL,NULL,''971b4da3-7af3-4892-a359-f99fc6bd6f5a'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''992df9b8-ed71-402d-b8be-ef89b076dae2'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Ingreso'',N''Cobro'',''cb1aa1c9-8457-434a-8815-503a4fcc919d'',NULL,25,N''Venta B001-000042'',''2026-12-04T07:28:29.8006498'',8685,NULL,0,NULL,NULL,NULL,''76250a38-cc69-441c-9067-f7f077765145'',NULL,NULL,NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''adf3b7f3-ebdb-409c-9ae4-dd07121c30c2'',''b5efbde5-94b7-4477-8608-8a8a9b51d687'',N''Negocio'',N''Egreso'',N''Devolucion'',''5b33e367-1363-419e-9aeb-76f517bdb6d7'',NULL,59,N''Reembolso B001-000038'',''2026-11-24T07:28:29.8006498'',9670.5,NULL,0,NULL,NULL,NULL,NULL,NULL,NULL,''bd6d0623-3666-42a6-9841-1314891cdeb7'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'INSERT INTO [MovimientoInventario] ([Id],[ProductoId],[MateriaPrimaId],[Tipo],[Fecha],[Cantidad],[StockResultante],[CostoUnitario],[CompraId],[VentaId],[LoteId],[AjusteId],[DevolucionId],[Estado],[CreatedAt],[CreatedBy],[UpdatedAt],[UpdatedBy],[UserId]) VALUES
(''01943efe-77d5-4c47-8dd0-3dffbb5e56b9'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',NULL,N''SalidaVenta'',''2026-09-29T07:28:29.8006498'',-2,15,145,NULL,''7af62c78-5f8d-49f6-89bc-6e2c02860630'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''1007c8f4-6b9b-4de8-9202-5b1f28c3a67c'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',NULL,N''SalidaVenta'',''2026-08-21T07:28:29.8006498'',-1,5,52,NULL,''95b69380-ea8c-48b8-ac32-a2bfe84f5b05'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''12f10ee9-6346-46f0-8fa6-16d6ef49f535'',''a01c370f-15e2-4906-9be3-89d6432a305f'',NULL,N''EntradaCompra'',''2026-12-21T07:28:29.8006498'',6,18,39,''f77ee7b8-281e-4f2b-a7e4-fa6c17e99b38'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''14811a2b-88e0-4915-adc6-8e060ceeab69'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',NULL,N''SalidaVenta'',''2026-09-11T07:28:29.8006498'',-2,17,24,NULL,''c019464d-997f-4cee-8aa0-a663b238d6ca'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''2827262d-b1e3-41f0-b479-a91867a9ab14'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',NULL,N''SalidaVenta'',''2026-10-02T07:28:29.8006498'',-1,3,52,NULL,''e463be32-28bf-4bd7-83f2-962039c238ea'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3131cc79-82aa-47bb-9947-93dabb7924b7'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',NULL,N''SalidaVenta'',''2026-10-11T07:28:29.8006498'',-1,14,26,NULL,''f8c00a09-5ae6-42cd-bcdd-36d3ec96ca3e'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3ad9fad0-32a0-4d09-ba42-0f03758336bf'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',NULL,N''SalidaVenta'',''2026-11-25T07:28:29.8006498'',-1,13,26,NULL,''0a849591-6fec-4a15-800b-d993e5a15642'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3fa244a6-9a10-4384-bc83-a91a2d96fbe3'',''eb069e2e-caed-452b-a273-4b7ad8718895'',NULL,N''SalidaVenta'',''2026-12-25T07:28:29.8006498'',-1,9,398,NULL,''3ebe7ad2-9698-4c1b-8299-cf1ada8f5b58'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''40371812-3060-4705-941e-3c88c6a174ec'',''eb069e2e-caed-452b-a273-4b7ad8718895'',NULL,N''SalidaVenta'',''2026-08-12T07:28:29.8006498'',-1,12,398,NULL,''42859860-81a9-498f-bbf0-d816183fc7a7'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''429861f2-a4ce-4b9b-b883-b5d4a13ec781'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',NULL,N''SalidaVenta'',''2026-08-09T07:28:29.8006498'',-1,13,129,NULL,''ee5e0616-9d3c-44eb-8403-bd4a5cb433ff'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''452d431a-751d-4731-8d74-4437c7872b76'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',NULL,N''SalidaVenta'',''2026-11-04T07:28:29.8006498'',-2,10,175,NULL,''0a44f5c4-1bf3-4e5b-bfff-57718fb2ac94'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''47bc101a-1ba8-4d3a-ba69-5995f53055a8'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',NULL,N''SalidaVenta'',''2026-09-23T07:28:29.8006498'',-1,12,129,NULL,''62a4ecd6-b00e-4ac6-8535-6f51a630e418'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''48832cda-f6f9-42b2-aa62-b4d2da1616e4'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',NULL,N''EntradaCompra'',''2026-08-23T07:28:29.8006498'',6,11,162,''3a1072aa-313f-4d23-b198-5cd0c613e8cf'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4a853884-9f70-4605-9d8e-be6ae935bec4'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',NULL,N''SalidaVenta'',''2026-09-17T07:28:29.8006498'',-1,10,138,NULL,''a7bee446-dcd9-4d61-9f93-1f38136e9bbc'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4e7f65a1-1c88-4848-90a1-93a5c49ac06d'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',NULL,N''SalidaVenta'',''2026-10-20T07:28:29.8006498'',-1,13,8,NULL,''bb635a19-46b7-477c-962f-819351433066'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''50a41a05-4a8b-442b-9614-c8a4f2346a3e'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',NULL,N''SalidaVenta'',''2026-12-13T07:28:29.8006498'',-1,8,162,NULL,''66b5831a-c4ce-4edb-a9be-3d1dbe1cca7f'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''52d741fe-f18a-41a6-bfdf-f9447ebf7d0e'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',NULL,N''SalidaVenta'',''2026-11-13T07:28:29.8006498'',-1,14,145,NULL,''476dd69f-ce53-4a5a-be46-b7cbc100544d'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''551bca9c-bd58-4749-9876-e19a6b9f12da'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',NULL,N''SalidaVenta'',''2026-11-22T07:28:29.8006498'',-2,10,26,NULL,''1048fdac-d097-465f-8bed-91ce5c865838'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''56026c81-d6d0-4be5-81ba-fc3655fa83f6'',NULL,''1077144a-5702-4d93-b4a9-aac36c5f4af2'',N''EntradaCompra'',''2026-08-22T07:28:29.8006498'',10,30,10,''e824d33f-d6f2-4925-8e95-6d667c8fb0b8'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5a48c5a7-4a13-4d7d-af53-5725848c7b42'',''a01c370f-15e2-4906-9be3-89d6432a305f'',NULL,N''SalidaVenta'',''2026-10-23T07:28:29.8006498'',-1,12,39,NULL,''3104440e-857a-4c84-819b-04f5efd70ebd'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5c2e789b-5917-467f-af84-87125afb0b45'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',NULL,N''SalidaVenta'',''2026-10-26T07:28:29.8006498'',-1,16,24,NULL,''6d2b6da6-dc66-4ad5-af00-c7c7b4d63256'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5e8f0d9c-f1ed-4d99-8f52-81fd73d56cae'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',NULL,N''SalidaVenta'',''2026-08-15T07:28:29.8006498'',-1,17,145,NULL,''f874e7e7-1cef-4887-b81d-8cbe2985f006'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''613316c6-24f7-4563-b569-9b5d1d984729'',NULL,''71b68f78-1a36-424a-b2cc-09c18747ff66'',N''EntradaCompra'',''2026-08-22T07:28:29.8006498'',150,500,0.05,''e824d33f-d6f2-4925-8e95-6d667c8fb0b8'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6342c915-0c85-4be4-b899-a723bbaac58a'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',NULL,N''EntradaCompra'',''2026-08-13T07:28:29.8006498'',6,13,175,''a098fb23-cda7-4e67-829b-34ce46ae7018'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6834affe-6cd2-48b7-90be-2c7e3c8c49c0'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',NULL,N''SalidaVenta'',''2026-08-24T07:28:29.8006498'',-2,3,26,NULL,''2072e456-eddf-4427-b263-be0973ee5282'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''68617c8c-1021-4fd3-91d5-1ea6b9d5a025'',''a01c370f-15e2-4906-9be3-89d6432a305f'',NULL,N''SalidaVenta'',''2026-12-07T07:28:29.8006498'',-1,12,39,NULL,''9b3b1c61-de58-4b77-869a-ee8a49cf5a18'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6cd3609c-2ca2-49ca-af3b-6857a8966ee6'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',NULL,N''EntradaCompra'',''2026-08-17T07:28:29.8006498'',6,11,138,''d5109185-15a5-4af8-b3a7-2e01ae31a108'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''72f2b28a-5c9b-48dc-9df9-8dd3a1e80df5'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',NULL,N''SalidaVenta'',''2026-08-27T07:28:29.8006498'',-1,5,26,NULL,''e9cade9d-92ab-437c-a816-612acb11d66f'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''776c1e5e-d23e-4f62-a1e9-5dd9dac3cadb'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',NULL,N''SalidaVenta'',''2026-08-06T07:28:29.8006498'',-2,7,175,NULL,''ff650228-971c-41ff-b24d-a008ef29c0b1'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7863b80a-57d1-4aa2-b62b-5061866d8da9'',''eb069e2e-caed-452b-a273-4b7ad8718895'',NULL,N''SalidaVenta'',''2026-11-10T07:28:29.8006498'',-1,10,398,NULL,''93000d56-854c-4852-a14f-36d71ed1a291'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7d22163d-f2e7-489c-92fa-27a4cf7de694'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',NULL,N''SalidaVenta'',''2026-10-29T07:28:29.8006498'',-1,9,162,NULL,''f24ddc3d-8748-40e3-8f42-047d08ca7b1c'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7f7c177c-608c-4619-aaef-705ec9294459'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',NULL,N''SalidaVenta'',''2026-12-22T07:28:29.8006498'',-1,10,129,NULL,''a85f6d45-aae4-4d75-bce7-25c3ca262c3b'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''820d1c6e-d54a-487c-ad8b-8805ac592dad'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',NULL,N''SalidaVenta'',''2026-11-19T07:28:29.8006498'',-1,12,52,NULL,''86c61ec0-2b2f-4f10-81d6-05e87bb4edfd'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''824952fb-e2d3-443f-9057-6b16bc1ad8c6'',''eb069e2e-caed-452b-a273-4b7ad8718895'',NULL,N''SalidaVenta'',''2026-09-26T07:28:29.8006498'',-1,11,398,NULL,''698cb310-984b-4a5a-a854-fb366ff105f2'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''849ffdc0-359c-4c82-b85b-df4d3e20877f'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',NULL,N''SalidaVenta'',''2026-09-05T07:28:29.8006498'',-1,14,8,NULL,''21177180-c684-4bc0-94ce-33dac98304d4'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''895353c3-f834-4182-a926-6b2e35eecba5'',''b3d12b76-e29f-479c-8b48-f1ab82776305'',NULL,N''SalidaVenta'',''2026-10-14T07:28:29.8006498'',-1,1,76,NULL,''efed5ceb-6726-4c39-b3fc-9fb4920b7788'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8a9eb9fa-5c71-4e53-9b1a-b99bb6507895'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',NULL,N''SalidaVenta'',''2026-11-01T07:28:29.8006498'',-1,9,138,NULL,''ccaa9ab6-8396-403a-8b50-ccf612ef70b8'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8dfcd260-b0ad-4d36-8033-ee69dbcdaa05'',''e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',NULL,N''SalidaVenta'',''2026-09-02T07:28:29.8006498'',-1,6,177,NULL,''ff1a46e4-3d90-4521-bd3a-cd5e15347f20'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''95bceeec-3035-4b21-8ccf-64c94afc4d69'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',NULL,N''SalidaVenta'',''2026-08-18T07:28:29.8006498'',-1,4,52,NULL,''5b9edffe-0039-4422-b387-8f0379b70606'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a16d8160-4d3a-410d-b738-b348cc1d8274'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',NULL,N''SalidaVenta'',''2026-10-05T07:28:29.8006498'',-1,13,52,NULL,''fb9be34b-1af0-4ba2-afe0-260317ba8b22'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a6d87354-b3e2-487d-b8b2-e7ccb5b9ca40'',''e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',NULL,N''SalidaVenta'',''2026-10-17T07:28:29.8006498'',-2,4,177,NULL,''286bd4dd-ad50-4e61-a782-e4da300a70b3'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a7ddc5fb-87c8-4592-8239-9654d036dad4'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',NULL,N''SalidaVenta'',''2026-10-08T07:28:29.8006498'',-1,12,26,NULL,''97f8a6e8-2e42-4102-99b9-47333a744e51'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a88229cf-db43-4830-9704-4715d46ae27a'',''eb069e2e-caed-452b-a273-4b7ad8718895'',NULL,N''EntradaCompra'',''2026-08-04T07:28:29.8006498'',6,13,398,''af8cd84f-64b9-4a6a-985d-2fc0c2d1f69a'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''aa7d480a-2678-488c-857b-6efb0a9e2f2c'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',NULL,N''SalidaVenta'',''2026-12-16T07:28:29.8006498'',-1,8,138,NULL,''34b2f43e-91aa-4ec4-9f78-8bb2c2532d96'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b0cbc796-282c-4702-8baf-cee96beefe85'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',NULL,N''EntradaCompra'',''2026-11-20T07:28:29.8006498'',6,22,24,''4a2e5a1a-da76-4270-ac8c-d97304599ff1'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b564cb1c-8315-478a-ba0e-27ea6445fae3'',''6bd99f75-3389-4487-9410-0588f8ecc6fb'',NULL,N''SalidaVenta'',''2026-08-03T07:28:29.8006498'',-1,5,138,NULL,''e3d8dcb3-2b31-46e4-93fd-6c317aea4e77'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b5e0577d-d0d2-45f2-b298-0155e77d0423'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',NULL,N''EntradaCompra'',''2026-08-09T07:28:29.8006498'',6,14,129,''0f817243-e6d2-49c1-bbf2-517ba1e14f9f'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b952e7c2-ed08-42f4-9164-60b8ce7a9620'',''70421272-ec6b-4663-a9c5-11fe9641ebf3'',NULL,N''SalidaVenta'',''2026-12-10T07:28:29.8006498'',-2,20,24,NULL,''52332ff0-7a0c-41f1-ab3c-bb54db2325b0'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c2f161b6-eadf-4d67-8752-95f10546fb4b'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',NULL,N''EntradaCompra'',''2026-12-26T07:28:29.8006498'',6,18,8,''bfdb65b6-cbd0-476c-b00f-eef742350fa0'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c6877bae-0aa8-4deb-9de1-d033c1273066'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',NULL,N''SalidaVenta'',''2026-12-28T07:28:29.8006498'',-2,12,145,NULL,''d5dca5a9-1a58-42a9-adaa-1492c8221cc1'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c7ca3f24-e26f-4423-829d-c7bbd7d0b359'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',NULL,N''SalidaVenta'',''2026-09-20T07:28:29.8006498'',-1,12,175,NULL,''b6d04964-93f4-4726-806a-a1046d2aea3b'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''c7e50389-f1af-4539-8845-742a1ceaed1d'',''9f87e098-c7ef-48c2-a267-bf981111fdf9'',NULL,N''SalidaVenta'',''2026-11-07T07:28:29.8006498'',-1,11,129,NULL,''bd173755-fd53-4f49-9a4b-9af4c031fabe'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ca064e2d-9cea-492f-99c8-271bfb6429c2'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',NULL,N''SalidaVenta'',''2026-11-16T07:28:29.8006498'',-1,12,52,NULL,''30e4a7a9-2c11-4765-93d6-581fbf96f0fc'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d4bf12fa-8636-46bc-ba9b-c5a3e848e1c4'',NULL,''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',N''EntradaCompra'',''2026-08-22T07:28:29.8006498'',250,750,0.1,''e824d33f-d6f2-4925-8e95-6d667c8fb0b8'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e22084f2-f411-4424-ae4e-b8d1764caf1b'',''28eb9bb1-90a3-4f08-8ca5-6a5f8f491e65'',NULL,N''EntradaCompra'',''2026-07-31T07:28:29.8006498'',6,18,145,''c396090c-2700-4d69-8c97-91f89db11f0d'',NULL,NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''eac7e792-cb28-4da3-ad88-ae71ecbd60e8'',''b3d12b76-e29f-479c-8b48-f1ab82776305'',NULL,N''SalidaVenta'',''2026-11-28T07:28:29.8006498'',-1,0,76,NULL,''1396a267-1024-423b-8620-686a0d11f273'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ee3d9e60-adde-467a-9123-deaa96178e17'',''e17b5388-f698-45ae-b1f0-1ee0e15a6a85'',NULL,N''SalidaVenta'',''2026-12-01T07:28:29.8006498'',-1,3,177,NULL,''47036ac5-0235-44ce-8ccd-81c0876f9722'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ef0e95e1-6c58-4f87-91d5-817f4e42940e'',''3428d834-cb43-4bfe-a84a-ba5fedc9d183'',NULL,N''SalidaVenta'',''2026-09-14T07:28:29.8006498'',-1,10,162,NULL,''d42d9d3d-8920-4eb1-a87a-0a843d3ecf28'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''fd160ced-5e88-4f8e-b89e-6175cef1ae4e'',''b3d12b76-e29f-479c-8b48-f1ab82776305'',NULL,N''SalidaVenta'',''2026-08-30T07:28:29.8006498'',-1,2,76,NULL,''2957cad7-4832-4c66-be49-b01d2bfac86a'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''ffa8494e-d46a-4200-aeba-b5f36a1d4694'',''a01c370f-15e2-4906-9be3-89d6432a305f'',NULL,N''SalidaVenta'',''2026-09-08T07:28:29.8006498'',-1,13,39,NULL,''263dd4da-f651-47ff-ae39-c5748cfd6a94'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''34891934-8f67-4116-abfc-71377a071e40'',''e75bfca2-e10c-4096-a1c7-b8d60daa2960'',NULL,N''SalidaVenta'',''2026-12-19T07:28:29.8006498'',-1,9,175,NULL,''83201965-526f-4aa8-a260-8ce981750fd6'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''5dc536fe-e03c-4c8e-8c96-664b519da48e'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',NULL,N''SalidaVenta'',''2026-12-04T07:28:29.8006498'',-1,12,8,NULL,''8cbc1eb9-6777-4b57-af9b-b4b3c23f69ed'',NULL,NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''e97903ac-6106-4bf1-8101-382eda4f010d'',''b3865d04-1e4f-4cc9-9391-b7384c7df646'',NULL,N''AjusteNegativo'',''2026-12-28T07:28:29.8006498'',-1,17,8,NULL,NULL,NULL,''14b94178-57cb-4f8d-b9ec-e0a440745979'',NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''058a1e16-12aa-4215-8f47-5a2709d9cecb'',NULL,''1077144a-5702-4d93-b4a9-aac36c5f4af2'',N''ConsumoProduccion'',''2026-09-01T07:28:29.8006498'',-3,27,10,NULL,NULL,''1bf46eae-5936-4457-8d00-e7844c523bd3'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0b68528c-3589-455d-81a9-e542ae5481f5'',NULL,''71b68f78-1a36-424a-b2cc-09c18747ff66'',N''ConsumoProduccion'',''2026-10-16T07:28:29.8006498'',-100,100,0.05,NULL,NULL,''36956a80-277d-46d6-811a-5a1ab6a48b8d'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''0cf13f91-16ce-49d3-b8eb-632045a2e203'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',NULL,N''DevolucionCliente'',''2026-11-24T07:28:29.8006498'',1,11,26,NULL,NULL,NULL,NULL,''bd6d0623-3666-42a6-9841-1314891cdeb7'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''15d3465b-868b-41d1-a10c-f240805707ac'',NULL,''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',N''ConsumoProduccion'',''2026-10-01T07:28:29.8006498'',-100,450,0.1,NULL,NULL,''b8808b88-8387-4416-9b11-cb95ffcae2bf'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''279410c8-1d88-40cc-b1c9-e0abbb03eb1a'',NULL,''75649352-2f80-437a-97e1-b97b796aba6d'',N''ConsumoProduccion'',''2026-10-16T07:28:29.8006498'',-10,30,42,NULL,NULL,''36956a80-277d-46d6-811a-5a1ab6a48b8d'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''33d275c8-96c5-403d-9374-9802b968ec2a'',NULL,''71b68f78-1a36-424a-b2cc-09c18747ff66'',N''ConsumoProduccion'',''2026-10-01T07:28:29.8006498'',-100,200,0.05,NULL,NULL,''b8808b88-8387-4416-9b11-cb95ffcae2bf'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3464224c-50c9-4f38-91e7-9e77da441bb6'',NULL,''71b68f78-1a36-424a-b2cc-09c18747ff66'',N''ConsumoProduccion'',''2026-09-01T07:28:29.8006498'',-100,400,0.05,NULL,NULL,''1bf46eae-5936-4457-8d00-e7844c523bd3'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''3b8e084c-80e2-4769-8cbf-a376973972f9'',''603c053a-298e-4ec5-8f00-333cd9f90c08'',NULL,N''EntradaProduccion'',''2026-09-16T10:28:29.8006498'',10,13,26,NULL,NULL,''2f9601f4-83b4-4ab4-adb6-83bffe6b3250'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''4f75579f-6b0f-4f35-8558-e3479c9e63e1'',NULL,''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',N''ConsumoProduccion'',''2026-10-16T07:28:29.8006498'',-100,350,0.1,NULL,NULL,''36956a80-277d-46d6-811a-5a1ab6a48b8d'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''6060bbe3-0b01-43eb-88f4-cc9d97bf51e2'',NULL,''d2e64567-d37a-4ccc-a995-1374e454ed11'',N''ConsumoProduccion'',''2026-09-01T07:28:29.8006498'',-10,40,16,NULL,NULL,''1bf46eae-5936-4457-8d00-e7844c523bd3'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''66a7d21a-b792-4194-9b29-fed33f37cd52'',NULL,''1077144a-5702-4d93-b4a9-aac36c5f4af2'',N''ConsumoProduccion'',''2026-10-16T07:28:29.8006498'',-3,18,10,NULL,NULL,''36956a80-277d-46d6-811a-5a1ab6a48b8d'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''67e79c77-ada1-4cf2-be9e-81b138433252'',''e892b76e-3712-4f9d-a0bc-c6faf0a3d84e'',NULL,N''EntradaProduccion'',''2026-10-16T10:28:29.8006498'',10,13,52,NULL,NULL,''36956a80-277d-46d6-811a-5a1ab6a48b8d'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''70d820dd-42e9-40b9-962e-104473b8e788'',NULL,''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',N''ConsumoProduccion'',''2026-09-01T07:28:29.8006498'',-100,650,0.1,NULL,NULL,''1bf46eae-5936-4457-8d00-e7844c523bd3'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''7e300623-1b8b-403c-bdcb-173447e57d65'',NULL,''2e06576b-13c7-4676-b9a1-0639cbd36ba0'',N''ConsumoProduccion'',''2026-09-16T07:28:29.8006498'',-100,550,0.1,NULL,NULL,''2f9601f4-83b4-4ab4-adb6-83bffe6b3250'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''8a725faf-cc02-4450-ace1-61ccd9721bf4'',NULL,''1077144a-5702-4d93-b4a9-aac36c5f4af2'',N''ConsumoProduccion'',''2026-09-16T07:28:29.8006498'',-3,24,10,NULL,NULL,''2f9601f4-83b4-4ab4-adb6-83bffe6b3250'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''9791d8ea-a2ba-4b77-baf3-a785cae55c7d'',''37b23c53-6aec-4b31-bdb2-055e8f296270'',NULL,N''EntradaProduccion'',''2026-10-01T10:28:29.8006498'',9,14,57.78,NULL,NULL,''b8808b88-8387-4416-9b11-cb95ffcae2bf'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''a08dde6c-1838-4325-b684-304028ecac49'',NULL,''71b68f78-1a36-424a-b2cc-09c18747ff66'',N''ConsumoProduccion'',''2026-09-16T07:28:29.8006498'',-100,300,0.05,NULL,NULL,''2f9601f4-83b4-4ab4-adb6-83bffe6b3250'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''b89092be-72a5-4d5b-8d7d-d03364548aad'',NULL,''75649352-2f80-437a-97e1-b97b796aba6d'',N''ConsumoProduccion'',''2026-10-01T07:28:29.8006498'',-10,40,42,NULL,NULL,''b8808b88-8387-4416-9b11-cb95ffcae2bf'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''bd5a9bf3-5f2d-4c73-a673-f3a10447cd03'',''809df547-d018-4fa7-8eb6-eaca4c5861fd'',NULL,N''EntradaProduccion'',''2026-09-01T10:28:29.8006498'',10,15,26,NULL,NULL,''1bf46eae-5936-4457-8d00-e7844c523bd3'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d1d3282b-30af-4f39-962d-c75ade4ee828'',NULL,''d2e64567-d37a-4ccc-a995-1374e454ed11'',N''ConsumoProduccion'',''2026-09-16T07:28:29.8006498'',-10,30,16,NULL,NULL,''2f9601f4-83b4-4ab4-adb6-83bffe6b3250'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d3479881-e201-4c11-a6f1-03ffa8c786c0'',NULL,''1077144a-5702-4d93-b4a9-aac36c5f4af2'',N''ConsumoProduccion'',''2026-10-01T07:28:29.8006498'',-3,21,10,NULL,NULL,''b8808b88-8387-4416-9b11-cb95ffcae2bf'',NULL,NULL,N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360''),
(''d9d25dde-5ebc-4393-9421-f33d2426ae83'',''a01c370f-15e2-4906-9be3-89d6432a305f'',NULL,N''DevolucionCliente'',''2026-10-25T07:28:29.8006498'',1,13,39,NULL,NULL,NULL,NULL,''0601388f-d413-429f-b481-3822f9595c47'',N''Activo'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''2026-12-30T07:28:30.5428949'',''30cd8d95-4280-400b-9913-5e528515e360'',''30cd8d95-4280-400b-9913-5e528515e360'');';
EXEC sys.sp_executesql N'IF (SELECT COUNT(*) FROM [Usuario]) <> 1 THROW 50003, N''Error en Usuario.'', 1;
IF (SELECT COUNT(*) FROM [Categoria]) <> 8 THROW 50003, N''Error en Categoria.'', 1;
IF (SELECT COUNT(*) FROM [CategoriaFinanciera]) <> 5 THROW 50003, N''Error en CategoriaFinanciera.'', 1;
IF (SELECT COUNT(*) FROM [CategoriaPersonal]) <> 8 THROW 50003, N''Error en CategoriaPersonal.'', 1;
IF (SELECT COUNT(*) FROM [Cliente]) <> 12 THROW 50003, N''Error en Cliente.'', 1;
IF (SELECT COUNT(*) FROM [Cuenta]) <> 6 THROW 50003, N''Error en Cuenta.'', 1;
IF (SELECT COUNT(*) FROM [MetaAhorro]) <> 1 THROW 50003, N''Error en MetaAhorro.'', 1;
IF (SELECT COUNT(*) FROM [Negocio]) <> 1 THROW 50003, N''Error en Negocio.'', 1;
IF (SELECT COUNT(*) FROM [Notificacion]) <> 2 THROW 50003, N''Error en Notificacion.'', 1;
IF (SELECT COUNT(*) FROM [Preferencias]) <> 1 THROW 50003, N''Error en Preferencias.'', 1;
IF (SELECT COUNT(*) FROM [Proveedor]) <> 6 THROW 50003, N''Error en Proveedor.'', 1;
IF (SELECT COUNT(*) FROM [Recordatorio]) <> 1 THROW 50003, N''Error en Recordatorio.'', 1;
IF (SELECT COUNT(*) FROM [GastoHormiga]) <> 18 THROW 50003, N''Error en GastoHormiga.'', 1;
IF (SELECT COUNT(*) FROM [Presupuesto]) <> 42 THROW 50003, N''Error en Presupuesto.'', 1;
IF (SELECT COUNT(*) FROM [Pedido]) <> 12 THROW 50003, N''Error en Pedido.'', 1;
IF (SELECT COUNT(*) FROM [CierreCaja]) <> 1 THROW 50003, N''Error en CierreCaja.'', 1;
IF (SELECT COUNT(*) FROM [GastoPersonal]) <> 42 THROW 50003, N''Error en GastoPersonal.'', 1;
IF (SELECT COUNT(*) FROM [IngresoPersonal]) <> 6 THROW 50003, N''Error en IngresoPersonal.'', 1;
IF (SELECT COUNT(*) FROM [Transferencia]) <> 1 THROW 50003, N''Error en Transferencia.'', 1;
IF (SELECT COUNT(*) FROM [Compra]) <> 10 THROW 50003, N''Error en Compra.'', 1;
IF (SELECT COUNT(*) FROM [MateriaPrima]) <> 5 THROW 50003, N''Error en MateriaPrima.'', 1;
IF (SELECT COUNT(*) FROM [Producto]) <> 15 THROW 50003, N''Error en Producto.'', 1;
IF (SELECT COUNT(*) FROM [AjusteInventario]) <> 1 THROW 50003, N''Error en AjusteInventario.'', 1;
IF (SELECT COUNT(*) FROM [PedidoHistorialEstado]) <> 27 THROW 50003, N''Error en PedidoHistorialEstado.'', 1;
IF (SELECT COUNT(*) FROM [Venta]) <> 50 THROW 50003, N''Error en Venta.'', 1;
IF (SELECT COUNT(*) FROM [CuentaPorPagar]) <> 4 THROW 50003, N''Error en CuentaPorPagar.'', 1;
IF (SELECT COUNT(*) FROM [CompraDetalle]) <> 12 THROW 50003, N''Error en CompraDetalle.'', 1;
IF (SELECT COUNT(*) FROM [PedidoDetalle]) <> 12 THROW 50003, N''Error en PedidoDetalle.'', 1;
IF (SELECT COUNT(*) FROM [Receta]) <> 4 THROW 50003, N''Error en Receta.'', 1;
IF (SELECT COUNT(*) FROM [Cobro]) <> 55 THROW 50003, N''Error en Cobro.'', 1;
IF (SELECT COUNT(*) FROM [VentaDetalle]) <> 50 THROW 50003, N''Error en VentaDetalle.'', 1;
IF (SELECT COUNT(*) FROM [PagoProveedor]) <> 2 THROW 50003, N''Error en PagoProveedor.'', 1;
IF (SELECT COUNT(*) FROM [LoteProduccion]) <> 4 THROW 50003, N''Error en LoteProduccion.'', 1;
IF (SELECT COUNT(*) FROM [RecetaInsumo]) <> 16 THROW 50003, N''Error en RecetaInsumo.'', 1;
IF (SELECT COUNT(*) FROM [Devolucion]) <> 4 THROW 50003, N''Error en Devolucion.'', 1;
IF (SELECT COUNT(*) FROM [MovimientoFinanciero]) <> 127 THROW 50003, N''Error en MovimientoFinanciero.'', 1;
IF (SELECT COUNT(*) FROM [MovimientoInventario]) <> 85 THROW 50003, N''Error en MovimientoInventario.'', 1;';
EXEC sys.sp_executesql N'IF (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory) <> 8 THROW 50006, N''Historial incompleto.'', 1;
IF EXISTS (SELECT 1 FROM dbo.Cuenta c WHERE c.Saldo <> c.SaldoInicial + (SELECT COALESCE(SUM(CASE Tipo WHEN ''Ingreso'' THEN Monto ELSE -Monto END),0) FROM dbo.MovimientoFinanciero WHERE CuentaId=c.Id)) THROW 50007, N''Revisar saldos.'', 1;
IF EXISTS (SELECT 1 FROM dbo.Producto p WHERE p.Stock <> p.StockInicial + (SELECT COALESCE(SUM(Cantidad),0) FROM dbo.MovimientoInventario WHERE ProductoId=p.Id)) THROW 50008, N''Revisar inventario.'', 1;';

IF COL_LENGTH('dbo.LoteProduccion','ProductoId') IS NULL OR COL_LENGTH('dbo.AjusteInventario','MateriaPrimaId') IS NULL OR COL_LENGTH('dbo.AjusteInventario','ProductoId') IS NULL
 THROW 50004, N'Faltan columnas de inventario.', 1;
IF (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0)<>42
 THROW 50005, N'Cantidad de tablas inesperada.', 1;
COMMIT;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
EXEC sys.sp_executesql N'SELECT DB_NAME() AS BaseInstalada, (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory) AS Migraciones, (SELECT COUNT(*) FROM dbo.Producto) AS Productos, (SELECT COUNT(*) FROM dbo.Venta) AS Ventas, (SELECT COUNT(*) FROM dbo.Cuenta) AS Cuentas;';
GO
