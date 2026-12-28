BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261031060130_MoveToDbo'
)
BEGIN
    ALTER SCHEMA [dbo] TRANSFER [lab].[tb_users];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261031060130_MoveToDbo'
)
BEGIN
    ALTER SCHEMA [dbo] TRANSFER [lab].[tb_otp_codes];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261031060130_MoveToDbo'
)
BEGIN
    ALTER SCHEMA [dbo] TRANSFER [lab].[tb_companies];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261031060130_MoveToDbo'
)
BEGIN
    IF SCHEMA_ID(N'lab') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'lab')) EXEC(N'DROP SCHEMA [lab]');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261031060130_MoveToDbo'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261031060130_MoveToDbo', N'10.0.14');
END;

COMMIT;
GO

