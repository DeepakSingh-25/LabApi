-- Pending signups: user aur company ab sahi OTP ke baad hi bante hain
-- API restart par yahi migration khud lagti hai (Database:ApplyMigrationsOnStartup); ye file haath se chalane ke liye hai.
-- Isse pehle wali saari files chal chuki honi chahiye. Do baar chal jaye to bhi kuch kharab nahi hota.
-- XACT_ABORT: koi bhi error -> poora rollback. QUOTED_IDENTIFIER: filtered index ke liye zaroori (sqlcmd mein default OFF).
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225073200_PendingSignups'
)
BEGIN
    CREATE TABLE [dbo].[tb_pending_signups] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyName] nvarchar(100) NOT NULL,
        [Labin] nvarchar(15) NOT NULL,
        [RegistrationType] nvarchar(20) NOT NULL,
        [State] nvarchar(50) NOT NULL,
        [FirstName] nvarchar(50) NOT NULL,
        [LastName] nvarchar(50) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [MobileNo] nvarchar(10) NOT NULL,
        [PasswordHash] nvarchar(200) NOT NULL,
        [CodeHash] varchar(64) NOT NULL,
        [ExpiresOn] datetime2 NOT NULL,
        [Attempts] int NOT NULL,
        [VerifiedOn] datetime2 NULL,
        [ConsumedOn] datetime2 NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_pending_signups] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225073200_PendingSignups'
)
BEGIN
    CREATE INDEX [IX_tb_pending_signups_Email_CreatedOn] ON [dbo].[tb_pending_signups] ([Email], [CreatedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225073200_PendingSignups'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_pending_signups_Email_Open] ON [dbo].[tb_pending_signups] ([Email]) WHERE [ConsumedOn] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225073200_PendingSignups'
)
BEGIN
    CREATE INDEX [IX_tb_pending_signups_MobileNo] ON [dbo].[tb_pending_signups] ([MobileNo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225073200_PendingSignups'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225073200_PendingSignups', N'10.0.14');
END;

COMMIT;
GO
