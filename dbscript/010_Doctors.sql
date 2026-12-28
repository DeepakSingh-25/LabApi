-- 010_Doctors: Doctors ka naya table (tb_doctors). Koi purana table ya data nahi badalta.
-- 006 se 009 ke baad chalao, taaki migration history kram mein rahe.
-- Database: Lab. Do baar chal jaye to bhi kuch kharab nahi hota.
-- XACT_ABORT: koi bhi error -> poora rollback. QUOTED_IDENTIFIER: filtered index ke liye zaroori (sqlcmd mein default OFF).
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224113502_Doctors'
)
BEGIN
    CREATE TABLE [dbo].[tb_doctors] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Specialization] nvarchar(100) NOT NULL,
        [Hospital] nvarchar(150) NULL,
        [MobileNo] nvarchar(15) NOT NULL,
        [Email] nvarchar(256) NULL,
        [Address] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_doctors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_doctors_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224113502_Doctors'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_doctors_CompanyId_MobileNo_Name] ON [dbo].[tb_doctors] ([CompanyId], [MobileNo], [Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224113502_Doctors'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224113502_Doctors', N'10.0.14');
END;

COMMIT;
GO

