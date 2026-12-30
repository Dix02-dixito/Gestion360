-- Gestión360 | SQL Server 2022 | Instalación limpia sin datos de usuario
-- Ejecutar el archivo completo en SSMS con permisos para crear la base Gestion360.
-- Si ya tiene tablas, se detendrá sin sustituirlas. Para actualizar, usa --migrar.
-- Después crea tu administrador con el comando --crear-admin de la API.
IF DB_ID(N'Gestion360') IS NULL AND @@TRANCOUNT=0
    EXEC(N'CREATE DATABASE [Gestion360]');
GO
USE [Gestion360];
GO
IF DB_NAME() <> N'Gestion360' OR @@TRANCOUNT<>0 OR SCHEMA_NAME()<>N'dbo' OR ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CONTROL'),0)<>1
    THROW 50001, N'Abra una sesión nueva en Gestion360 con permisos de propietario y esquema dbo.', 1;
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
    [Ruc] nvarchar(11) NULL,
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
    CONSTRAINT [CK_Proveedor_Ruc] CHECK ([Ruc] IS NULL OR (LEN([Ruc]) = 11 AND [Ruc] NOT LIKE ''%[^0-9]%'')),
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
EXEC sys.sp_executesql N'CREATE UNIQUE INDEX [IX_Proveedor_UserId_Ruc] ON [Proveedor] ([UserId], [Ruc]) WHERE [Ruc] IS NOT NULL;';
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
EXEC sys.sp_executesql N'INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion) VALUES (N''20261228165846_Inicial'',N''10.0.16''), (N''20261228190057_RecuperacionSegura'',N''10.0.16''), (N''20261228203622_DocumentosComerciales'',N''10.0.16''), (N''20261228205047_CreditoDevolucion'',N''10.0.16''), (N''20261228220808_ComprasProduccion'',N''10.0.16''), (N''20261228223632_FinanzasYCaja'',N''10.0.16''), (N''20261228230422_FinanzasPersonales'',N''10.0.16''), (N''20261229022043_AvisosProgramados'',N''10.0.16''), (N''20261230185956_RucOpcional'',N''10.0.16'');';
EXEC sys.sp_executesql N'IF (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory) <> 9 THROW 50006, N''Historial incompleto.'', 1;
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
