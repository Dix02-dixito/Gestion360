-- Gestión360 | SQL Server 2022 | RUC opcional en proveedores
-- En SSMS, selecciona la base actual de Gestión360 y ejecuta todo el archivo.
-- Requiere la migración AvisosProgramados. Si falta, actualiza con --migrar desde la API.
-- El bloque de EF Core puede volver a ejecutarse sin repetir una migración aplicada.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
IF @@TRANCOUNT <> 0 OR SCHEMA_NAME() <> N'dbo'
    THROW 50001, N'Usa una sesión nueva con esquema dbo en la base actual de Gestión360.', 1;
IF OBJECT_ID(N'dbo.Proveedor', N'U') IS NULL OR COL_LENGTH(N'dbo.Proveedor', N'Ruc') IS NULL
    OR OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 50002, N'Comprueba que seleccionaste la base de Gestión360.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261229022043_AvisosProgramados')
    THROW 50003, N'Faltan migraciones previas. Ejecuta la API con --migrar.', 1;

BEGIN TRY
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230185956_RucOpcional'
)
BEGIN
    DROP INDEX [IX_Proveedor_UserId_Ruc] ON [Proveedor];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230185956_RucOpcional'
)
BEGIN
    ALTER TABLE [Proveedor] DROP CONSTRAINT [CK_Proveedor_Ruc];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230185956_RucOpcional'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Proveedor]') AND [c].[name] = N'Ruc');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Proveedor] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Proveedor] ALTER COLUMN [Ruc] nvarchar(11) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230185956_RucOpcional'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Proveedor_UserId_Ruc] ON [Proveedor] ([UserId], [Ruc]) WHERE [Ruc] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230185956_RucOpcional'
)
BEGIN
    EXEC(N'ALTER TABLE [Proveedor] ADD CONSTRAINT [CK_Proveedor_Ruc] CHECK ([Ruc] IS NULL OR (LEN([Ruc]) = 11 AND [Ruc] NOT LIKE ''%[^0-9]%''))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230185956_RucOpcional'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230185956_RucOpcional', N'10.0.16');
END;

COMMIT;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;
GO
