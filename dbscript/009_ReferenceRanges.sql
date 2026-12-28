-- 009_ReferenceRanges: Reference Ranges ka naya table (tb_reference_ranges). Koi purana table ya data nahi badalta.
-- PEHLE 006, 007 aur 008 chalao; ye table tb_test_parameters se juda hai.
-- Database: Lab. Do baar chal jaye to bhi kuch kharab nahi hota.
-- XACT_ABORT: koi bhi error -> poora rollback. QUOTED_IDENTIFIER: filtered index ke liye zaroori (sqlcmd mein default OFF).
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224111216_ReferenceRanges'
)
BEGIN
    CREATE TABLE [dbo].[tb_reference_ranges] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [ParameterId] uniqueidentifier NOT NULL,
        [Gender] nvarchar(10) NOT NULL,
        [AgeFrom] int NOT NULL,
        [AgeTo] int NULL,
        [AgeUnit] nvarchar(10) NOT NULL,
        [MinValue] decimal(12,4) NULL,
        [MaxValue] decimal(12,4) NULL,
        [CriticalLow] decimal(12,4) NULL,
        [CriticalHigh] decimal(12,4) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_reference_ranges] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_reference_ranges_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_reference_ranges_tb_test_parameters_ParameterId] FOREIGN KEY ([ParameterId]) REFERENCES [dbo].[tb_test_parameters] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224111216_ReferenceRanges'
)
BEGIN
    CREATE INDEX [IX_tb_reference_ranges_CompanyId] ON [dbo].[tb_reference_ranges] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224111216_ReferenceRanges'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_reference_ranges_ParameterId_Gender_AgeUnit_AgeFrom] ON [dbo].[tb_reference_ranges] ([ParameterId], [Gender], [AgeUnit], [AgeFrom]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224111216_ReferenceRanges'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224111216_ReferenceRanges', N'10.0.14');
END;

COMMIT;
GO

