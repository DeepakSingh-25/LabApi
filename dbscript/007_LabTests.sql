-- 007_LabTests: Test Master ka naya table (tb_tests). Koi purana table ya data nahi badalta.
-- PEHLE 006_TestCategories.sql chalao; ye table usse juda hai.
-- Database: Lab. Do baar chal jaye to bhi kuch kharab nahi hota.
-- XACT_ABORT: koi bhi error -> poora rollback. QUOTED_IDENTIFIER: filtered index ke liye zaroori (sqlcmd mein default OFF).
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224104648_LabTests'
)
BEGIN
    CREATE TABLE [dbo].[tb_tests] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [SampleType] nvarchar(50) NOT NULL,
        [Container] nvarchar(100) NULL,
        [Price] decimal(10,2) NOT NULL,
        [TurnaroundHours] int NULL,
        [Preparation] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_tests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_tests_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_tests_tb_test_categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[tb_test_categories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224104648_LabTests'
)
BEGIN
    CREATE INDEX [IX_tb_tests_CategoryId] ON [dbo].[tb_tests] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224104648_LabTests'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_tests_CompanyId_Code] ON [dbo].[tb_tests] ([CompanyId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224104648_LabTests'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_tests_CompanyId_Name] ON [dbo].[tb_tests] ([CompanyId], [Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224104648_LabTests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224104648_LabTests', N'10.0.14');
END;

COMMIT;
GO

