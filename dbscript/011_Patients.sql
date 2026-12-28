-- 011_Patients: Patients ka naya table (tb_patients). Koi purana table ya data nahi badalta.
-- API restart par yahi migration khud lagti hai (Database:ApplyMigrationsOnStartup); ye file haath se chalane ke liye hai.
-- 006 se 010 ke baad chalao. Do baar chal jaye to bhi kuch kharab nahi hota.
-- XACT_ABORT: koi bhi error -> poora rollback. QUOTED_IDENTIFIER: filtered index ke liye zaroori (sqlcmd mein default OFF).
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224121123_Patients'
)
BEGIN
    CREATE TABLE [dbo].[tb_patients] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Number] int NOT NULL,
        [FirstName] nvarchar(50) NOT NULL,
        [LastName] nvarchar(50) NULL,
        [DateOfBirth] date NOT NULL,
        [IsDobEstimated] bit NOT NULL,
        [Gender] nvarchar(10) NOT NULL,
        [BloodGroup] nvarchar(3) NULL,
        [MobileNo] nvarchar(15) NOT NULL,
        [Email] nvarchar(256) NULL,
        [EmergencyContact] nvarchar(100) NULL,
        [Address] nvarchar(500) NULL,
        [MedicalHistory] nvarchar(1000) NULL,
        [Allergies] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_patients] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_patients_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224121123_Patients'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_patients_CompanyId_MobileNo_FirstName_LastName] ON [dbo].[tb_patients] ([CompanyId], [MobileNo], [FirstName], [LastName]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224121123_Patients'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_patients_CompanyId_Number] ON [dbo].[tb_patients] ([CompanyId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224121123_Patients'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224121123_Patients', N'10.0.14');
END;

COMMIT;
GO

