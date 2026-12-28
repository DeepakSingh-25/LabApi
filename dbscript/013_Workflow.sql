-- Bookings, billing, samples, laboratory, reports, settings, audit logs, staff department, inventory
-- API restart par yahi migration khud lagti hai (Database:ApplyMigrationsOnStartup); ye file haath se chalane ke liye hai.
-- Isse pehle wali saari files chal chuki honi chahiye. Do baar chal jaye to bhi kuch kharab nahi hota.
-- XACT_ABORT: koi bhi error -> poora rollback. QUOTED_IDENTIFIER: filtered index ke liye zaroori (sqlcmd mein default OFF).
SET QUOTED_IDENTIFIER ON;
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    ALTER TABLE [dbo].[tb_users] ADD [Department] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_audit_logs] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] uniqueidentifier NOT NULL,
        [At] datetime2 NOT NULL,
        [UserName] nvarchar(256) NOT NULL,
        [Role] nvarchar(50) NOT NULL,
        [Module] nvarchar(50) NOT NULL,
        [Action] nvarchar(20) NOT NULL,
        [Record] nvarchar(200) NOT NULL,
        [Details] nvarchar(1000) NULL,
        CONSTRAINT [PK_tb_audit_logs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_bookings] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Number] int NOT NULL,
        [PatientId] uniqueidentifier NOT NULL,
        [DoctorId] uniqueidentifier NULL,
        [BookingDate] date NOT NULL,
        [IsHomeCollection] bit NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CancelReason] nvarchar(300) NULL,
        [GrossAmount] decimal(12,2) NOT NULL,
        [DiscountAmount] decimal(12,2) NOT NULL,
        [TaxPercent] decimal(5,2) NOT NULL,
        [TaxAmount] decimal(12,2) NOT NULL,
        [NetAmount] decimal(12,2) NOT NULL,
        [PaidAmount] decimal(12,2) NOT NULL,
        [OrderSequence] int NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_bookings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_bookings_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_bookings_tb_doctors_DoctorId] FOREIGN KEY ([DoctorId]) REFERENCES [dbo].[tb_doctors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_bookings_tb_patients_PatientId] FOREIGN KEY ([PatientId]) REFERENCES [dbo].[tb_patients] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_inventory_items] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Category] nvarchar(30) NOT NULL,
        [Unit] nvarchar(30) NOT NULL,
        [MinStock] decimal(12,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_inventory_items] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_inventory_items_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_lab_settings] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Logo] nvarchar(max) NULL,
        [Accreditation] nvarchar(200) NULL,
        [TaxPercent] decimal(5,2) NOT NULL,
        [InvoiceNote] nvarchar(500) NULL,
        [RequireApproval] bit NOT NULL,
        [ShowRanges] bit NOT NULL,
        [HighlightAbnormal] bit NOT NULL,
        [ReportNote] nvarchar(500) NULL,
        [EmailBooking] bit NOT NULL,
        [EmailReport] bit NOT NULL,
        [EmailCritical] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_lab_settings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_lab_settings_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_report_templates] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [CategoryId] uniqueidentifier NULL,
        [PageSize] nvarchar(5) NOT NULL,
        [HeaderText] nvarchar(300) NULL,
        [FooterText] nvarchar(500) NULL,
        [ShowLogo] bit NOT NULL,
        [ShowSignature] bit NOT NULL,
        [SignatureText] nvarchar(200) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_report_templates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_report_templates_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_report_templates_tb_test_categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[tb_test_categories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_suppliers] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [ContactPerson] nvarchar(100) NOT NULL,
        [MobileNo] nvarchar(10) NOT NULL,
        [Email] nvarchar(256) NULL,
        [Address] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_suppliers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_suppliers_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_booking_items] (
        [Id] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [TestId] uniqueidentifier NULL,
        [PackageId] uniqueidentifier NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Price] decimal(10,2) NOT NULL,
        CONSTRAINT [PK_tb_booking_items] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_booking_items_tb_bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[tb_bookings] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_tb_booking_items_tb_packages_PackageId] FOREIGN KEY ([PackageId]) REFERENCES [dbo].[tb_packages] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_booking_items_tb_tests_TestId] FOREIGN KEY ([TestId]) REFERENCES [dbo].[tb_tests] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_payments] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [IsRefund] bit NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [Method] nvarchar(20) NOT NULL,
        [PaidOn] date NOT NULL,
        [Reference] nvarchar(100) NULL,
        [Reason] nvarchar(300) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_payments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_payments_tb_bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[tb_bookings] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_samples] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [SampleType] nvarchar(50) NOT NULL,
        [Container] nvarchar(100) NULL,
        [TestNames] nvarchar(2000) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [IsHomeCollection] bit NOT NULL,
        [CollectedOn] datetime2 NOT NULL,
        [CollectedBy] nvarchar(100) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [ReceivedOn] datetime2 NULL,
        [ReceivedBy] nvarchar(256) NULL,
        [RejectedOn] datetime2 NULL,
        [RejectedBy] nvarchar(256) NULL,
        [RejectReason] nvarchar(50) NULL,
        [RejectRemarks] nvarchar(500) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_samples] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_samples_tb_bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[tb_bookings] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_stock_batches] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [BatchNumber] nvarchar(50) NOT NULL,
        [ExpiryDate] date NULL,
        [Quantity] decimal(12,2) NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_stock_batches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_stock_batches_tb_inventory_items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [dbo].[tb_inventory_items] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_purchase_orders] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [Number] int NOT NULL,
        [SupplierId] uniqueidentifier NOT NULL,
        [OrderDate] date NOT NULL,
        [ExpectedDate] date NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [Total] decimal(14,2) NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_purchase_orders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_purchase_orders_tb_companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [dbo].[tb_companies] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_purchase_orders_tb_suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [dbo].[tb_suppliers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_test_orders] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [Sequence] int NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [TestId] uniqueidentifier NOT NULL,
        [TestCode] nvarchar(20) NOT NULL,
        [TestName] nvarchar(150) NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [SampleType] nvarchar(50) NOT NULL,
        [Container] nvarchar(100) NULL,
        [DueHours] int NULL,
        [Status] nvarchar(20) NOT NULL,
        [Priority] nvarchar(10) NOT NULL,
        [PriorityRank] int NOT NULL,
        [SampleId] uniqueidentifier NULL,
        [TechnicianId] uniqueidentifier NULL,
        [Attempt] int NOT NULL,
        [Remarks] nvarchar(500) NULL,
        [EnteredBy] nvarchar(256) NULL,
        [EnteredOn] datetime2 NULL,
        [VerifiedBy] nvarchar(256) NULL,
        [VerifiedOn] datetime2 NULL,
        [VerifierRemarks] nvarchar(500) NULL,
        [ApprovedBy] nvarchar(256) NULL,
        [ApprovedOn] datetime2 NULL,
        [ReportVersion] int NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_test_orders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_test_orders_tb_bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [dbo].[tb_bookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_test_orders_tb_samples_SampleId] FOREIGN KEY ([SampleId]) REFERENCES [dbo].[tb_samples] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_test_orders_tb_tests_TestId] FOREIGN KEY ([TestId]) REFERENCES [dbo].[tb_tests] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_test_orders_tb_users_TechnicianId] FOREIGN KEY ([TechnicianId]) REFERENCES [dbo].[tb_users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_purchase_lines] (
        [Id] uniqueidentifier NOT NULL,
        [PurchaseOrderId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [Quantity] decimal(12,2) NOT NULL,
        [UnitCost] decimal(12,2) NOT NULL,
        [Received] decimal(12,2) NOT NULL,
        CONSTRAINT [PK_tb_purchase_lines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_purchase_lines_tb_inventory_items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [dbo].[tb_inventory_items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_purchase_lines_tb_purchase_orders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [dbo].[tb_purchase_orders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_stock_movements] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [ItemId] uniqueidentifier NOT NULL,
        [BatchId] uniqueidentifier NOT NULL,
        [PurchaseOrderId] uniqueidentifier NULL,
        [IsOut] bit NOT NULL,
        [Quantity] decimal(12,2) NOT NULL,
        [UnitCost] decimal(12,2) NULL,
        [MovedOn] date NOT NULL,
        [Note] nvarchar(200) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_stock_movements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_stock_movements_tb_inventory_items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [dbo].[tb_inventory_items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_stock_movements_tb_purchase_orders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [dbo].[tb_purchase_orders] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_tb_stock_movements_tb_stock_batches_BatchId] FOREIGN KEY ([BatchId]) REFERENCES [dbo].[tb_stock_batches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_retests] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [Attempt] int NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [RequestedBy] nvarchar(256) NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_retests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_retests_tb_test_orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[tb_test_orders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE TABLE [dbo].[tb_test_results] (
        [Id] uniqueidentifier NOT NULL,
        [CompanyId] uniqueidentifier NOT NULL,
        [OrderId] uniqueidentifier NOT NULL,
        [Attempt] int NOT NULL,
        [Position] int NOT NULL,
        [ParameterId] uniqueidentifier NULL,
        [Name] nvarchar(150) NOT NULL,
        [Unit] nvarchar(30) NULL,
        [Value] nvarchar(500) NOT NULL,
        [Flag] nvarchar(20) NULL,
        [RangeText] nvarchar(60) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [ModifiedOn] datetime2 NULL,
        [ModifiedBy] nvarchar(max) NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_tb_test_results] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_tb_test_results_tb_test_orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[tb_test_orders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_audit_logs_CompanyId_Id] ON [dbo].[tb_audit_logs] ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_booking_items_BookingId] ON [dbo].[tb_booking_items] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_booking_items_PackageId] ON [dbo].[tb_booking_items] ([PackageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_booking_items_TestId] ON [dbo].[tb_booking_items] ([TestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_bookings_CompanyId_BookingDate] ON [dbo].[tb_bookings] ([CompanyId], [BookingDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_bookings_CompanyId_Number] ON [dbo].[tb_bookings] ([CompanyId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_bookings_DoctorId] ON [dbo].[tb_bookings] ([DoctorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_bookings_PatientId] ON [dbo].[tb_bookings] ([PatientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_inventory_items_CompanyId_Code] ON [dbo].[tb_inventory_items] ([CompanyId], [Code]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_lab_settings_CompanyId] ON [dbo].[tb_lab_settings] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_payments_BookingId_Sequence] ON [dbo].[tb_payments] ([BookingId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_payments_CompanyId_PaidOn] ON [dbo].[tb_payments] ([CompanyId], [PaidOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_purchase_lines_ItemId] ON [dbo].[tb_purchase_lines] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_purchase_lines_PurchaseOrderId] ON [dbo].[tb_purchase_lines] ([PurchaseOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_purchase_orders_CompanyId_Number] ON [dbo].[tb_purchase_orders] ([CompanyId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_purchase_orders_SupplierId] ON [dbo].[tb_purchase_orders] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_report_templates_CategoryId] ON [dbo].[tb_report_templates] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_report_templates_CompanyId_Name] ON [dbo].[tb_report_templates] ([CompanyId], [Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_retests_OrderId_Attempt] ON [dbo].[tb_retests] ([OrderId], [Attempt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_samples_BookingId_Sequence] ON [dbo].[tb_samples] ([BookingId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_samples_CompanyId_Code] ON [dbo].[tb_samples] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_stock_batches_ItemId_BatchNumber] ON [dbo].[tb_stock_batches] ([ItemId], [BatchNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_stock_movements_BatchId] ON [dbo].[tb_stock_movements] ([BatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_stock_movements_CompanyId_MovedOn] ON [dbo].[tb_stock_movements] ([CompanyId], [MovedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_stock_movements_ItemId] ON [dbo].[tb_stock_movements] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_stock_movements_PurchaseOrderId] ON [dbo].[tb_stock_movements] ([PurchaseOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tb_suppliers_CompanyId_Name] ON [dbo].[tb_suppliers] ([CompanyId], [Name]) WHERE [IsDeleted] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_test_orders_BookingId_Sequence] ON [dbo].[tb_test_orders] ([BookingId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_test_orders_CompanyId_Status] ON [dbo].[tb_test_orders] ([CompanyId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_test_orders_SampleId] ON [dbo].[tb_test_orders] ([SampleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_test_orders_TechnicianId] ON [dbo].[tb_test_orders] ([TechnicianId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE INDEX [IX_tb_test_orders_TestId] ON [dbo].[tb_test_orders] ([TestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_tb_test_results_OrderId_Attempt_Position] ON [dbo].[tb_test_results] ([OrderId], [Attempt], [Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224130835_Workflow'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224130835_Workflow', N'10.0.14');
END;

COMMIT;
GO

