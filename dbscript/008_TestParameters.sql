-- 008_TestParameters: Test Parameters ka naya table (tb_test_parameters). Koi purana table ya data nahi badalta.
-- PEHLE 006_TestCategories.sql aur 007_LabTests.sql chalao; ye table tb_tests se juda hai.
-- Database: Lab. Do baar chal jaye to bhi kuch kharab nahi hota.
-- XACT_ABORT: koi bhi error -> poora rollback. QUOTED_IDENTIFIER: filtered index ke liye zaroori (sqlcmd mein default OFF).
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224105913_TestParameters'
)
BEGIN
    CREATE TABLE [dbo].[tb_test_parameters] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [TestId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Unit] nvarchar(30) NULL,
        [CriticalLow] decimal(12,4) NULL,
        [CriticalHigh] decimal(12,4) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_test_parameters] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_test_parameters_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_test_parameters_tb_tests_TestId] FOREIGN KEY ([TestId]) REFERENCES [dbo].[tb_tests] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224105913_TestParameters'
)
BEGIN
    CREATE INDEX [IX_tb_test_parameters_CompanyId] ON [dbo].[tb_test_parameters] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224105913_TestParameters'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_test_parameters_TestId_Name] ON [dbo].[tb_test_parameters] ([TestId], [Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224105913_TestParameters'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224105913_TestParameters', N'10.0.14');
END;

COMMIT;
GO

