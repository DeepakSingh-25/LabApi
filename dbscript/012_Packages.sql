-- 012_Packages: tb_packages aur tb_package_tests, dono naye table. Koi purana table ya data nahi badalta.
-- API restart par yahi migration khud lagti hai (Database:ApplyMigrationsOnStartup); ye file haath se chalane ke liye hai.
-- Isse pehle wali saari files chal chuki honi chahiye. Do baar chal jaye to bhi kuch kharab nahi hota.
-- XACT_ABORT: koi bhi error -> poora rollback. QUOTED_IDENTIFIER: filtered index ke liye zaroori (sqlcmd mein default OFF).
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224123420_Packages'
)
BEGIN
    CREATE TABLE [dbo].[tb_packages] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Price] decimal(10,2) NOT NULL,
        [ValidityDays] int NULL,
        [Description] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_packages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_packages_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224123420_Packages'
)
BEGIN
    CREATE TABLE [dbo].[tb_package_tests] (
        [PackageId] uniqueidentifier NOT NULL,
        [TestId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_tb_package_tests] PRIMARY KEY ([PackageId], [TestId]),
        CONSTRAINT [FK_tb_package_tests_tb_packages_PackageId] FOREIGN KEY ([PackageId]) REFERENCES [dbo].[tb_packages] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_tb_package_tests_tb_tests_TestId] FOREIGN KEY ([TestId]) REFERENCES [dbo].[tb_tests] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224123420_Packages'
)
BEGIN
    CREATE INDEX [IX_tb_package_tests_TestId] ON [dbo].[tb_package_tests] ([TestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224123420_Packages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_packages_CompanyId_Code] ON [dbo].[tb_packages] ([CompanyId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224123420_Packages'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_packages_CompanyId_Name] ON [dbo].[tb_packages] ([CompanyId], [Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224123420_Packages'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224123420_Packages', N'10.0.14');
END;

COMMIT;
GO

