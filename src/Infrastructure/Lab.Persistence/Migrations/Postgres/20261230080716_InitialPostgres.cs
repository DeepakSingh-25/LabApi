using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lab.Persistence.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.CreateTable(
                name: "tb_audit_logs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    At = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UserName = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    Role = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Module = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Action = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Record = table.Column<string>(type: "citext", maxLength: 200, nullable: false),
                    Details = table.Column<string>(type: "citext", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_audit_logs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tb_companies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalName = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    TradeName = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Labin = table.Column<string>(type: "citext", maxLength: 15, nullable: false),
                    Pan = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    RegistrationType = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    State = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    StateCode = table.Column<string>(type: "citext", maxLength: 2, nullable: false),
                    BusinessSize = table.Column<string>(type: "citext", maxLength: 20, nullable: true),
                    Industry = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    AddressLine1 = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    AddressLine2 = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    City = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Pincode = table.Column<string>(type: "citext", maxLength: 6, nullable: true),
                    Email = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "citext", maxLength: 15, nullable: true),
                    Website = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    BankName = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    AccountNo = table.Column<string>(type: "citext", maxLength: 20, nullable: true),
                    Ifsc = table.Column<string>(type: "citext", maxLength: 11, nullable: true),
                    Branch = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    TermsAndConditions = table.Column<string>(type: "citext", maxLength: 2000, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_companies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tb_pending_signups",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyName = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Labin = table.Column<string>(type: "citext", maxLength: 15, nullable: false),
                    RegistrationType = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    State = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    FirstName = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    MobileNo = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CodeHash = table.Column<string>(type: "character varying(64)", unicode: false, maxLength: 64, nullable: false),
                    ExpiresOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    VerifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConsumedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_pending_signups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "tb_doctors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Specialization = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Hospital = table.Column<string>(type: "citext", maxLength: 150, nullable: true),
                    MobileNo = table.Column<string>(type: "citext", maxLength: 15, nullable: false),
                    Email = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    Address = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_doctors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_doctors_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_inventory_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    Unit = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    MinStock = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_inventory_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_inventory_items_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_lab_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Logo = table.Column<string>(type: "citext", nullable: true),
                    Accreditation = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    TaxPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    InvoiceNote = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    RequireApproval = table.Column<bool>(type: "boolean", nullable: false),
                    ShowRanges = table.Column<bool>(type: "boolean", nullable: false),
                    HighlightAbnormal = table.Column<bool>(type: "boolean", nullable: false),
                    ReportNote = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    EmailBooking = table.Column<bool>(type: "boolean", nullable: false),
                    EmailReport = table.Column<bool>(type: "boolean", nullable: false),
                    EmailCritical = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_lab_settings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_lab_settings_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_packages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    ValidityDays = table.Column<int>(type: "integer", nullable: true),
                    Description = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_packages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_packages_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_patients",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    FirstName = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: false),
                    IsDobEstimated = table.Column<bool>(type: "boolean", nullable: false),
                    Gender = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    BloodGroup = table.Column<string>(type: "citext", maxLength: 3, nullable: true),
                    MobileNo = table.Column<string>(type: "citext", maxLength: 15, nullable: false),
                    Email = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    EmergencyContact = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Address = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    MedicalHistory = table.Column<string>(type: "citext", maxLength: 1000, nullable: true),
                    Allergies = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_patients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_patients_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_suppliers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    ContactPerson = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    MobileNo = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    Email = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    Address = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_suppliers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_suppliers_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_test_categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_test_categories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_test_categories_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    FirstName = table.Column<string>(type: "citext", maxLength: 50, nullable: false, defaultValue: ""),
                    LastName = table.Column<string>(type: "citext", maxLength: 50, nullable: false, defaultValue: ""),
                    FullName = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    MobileNo = table.Column<string>(type: "citext", maxLength: 10, nullable: true),
                    PasswordHash = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    EmailVerified = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    OnboardingCompleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    JobRole = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    Department = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    FailedLoginCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    LockoutEnd = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PasswordChangedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastLoginOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_users", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_users_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_stock_batches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchNumber = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_stock_batches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_stock_batches_tb_inventory_items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "tb_inventory_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_bookings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    DoctorId = table.Column<Guid>(type: "uuid", nullable: true),
                    BookingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsHomeCollection = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    CancelReason = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    GrossAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    TaxPercent = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    NetAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    PaidAmount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    OrderSequence = table.Column<int>(type: "integer", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_bookings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_bookings_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_bookings_tb_doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "tb_doctors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_bookings_tb_patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "tb_patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_purchase_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpectedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    Total = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_purchase_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_purchase_orders_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_purchase_orders_tb_suppliers_SupplierId",
                        column: x => x.SupplierId,
                        principalTable: "tb_suppliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_report_templates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    PageSize = table.Column<string>(type: "citext", maxLength: 5, nullable: false),
                    HeaderText = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    FooterText = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    ShowLogo = table.Column<bool>(type: "boolean", nullable: false),
                    ShowSignature = table.Column<bool>(type: "boolean", nullable: false),
                    SignatureText = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_report_templates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_report_templates_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_report_templates_tb_test_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "tb_test_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_tests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    SampleType = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Container = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    TurnaroundHours = table.Column<int>(type: "integer", nullable: true),
                    Preparation = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_tests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_tests_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_tests_tb_test_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "tb_test_categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_otp_codes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    Purpose = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    CodeHash = table.Column<string>(type: "character varying(64)", unicode: false, maxLength: 64, nullable: false),
                    ExpiresOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    VerifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConsumedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_otp_codes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_otp_codes_tb_users_UserId",
                        column: x => x.UserId,
                        principalTable: "tb_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_refresh_tokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RememberMe = table.Column<bool>(type: "boolean", nullable: false),
                    RevokedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReplacedByTokenId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByIp = table.Column<string>(type: "citext", maxLength: 45, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_refresh_tokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_refresh_tokens_tb_users_UserId",
                        column: x => x.UserId,
                        principalTable: "tb_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_payments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    IsRefund = table.Column<bool>(type: "boolean", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Method = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    PaidOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Reference = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    Reason = table.Column<string>(type: "citext", maxLength: 300, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_payments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_payments_tb_bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "tb_bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_samples",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    SampleType = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Container = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    TestNames = table.Column<string>(type: "citext", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    IsHomeCollection = table.Column<bool>(type: "boolean", nullable: false),
                    CollectedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CollectedBy = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    ReceivedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReceivedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    RejectedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    RejectReason = table.Column<string>(type: "citext", maxLength: 50, nullable: true),
                    RejectRemarks = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_samples", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_samples_tb_bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "tb_bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_purchase_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Received = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_purchase_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_purchase_lines_tb_inventory_items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "tb_inventory_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_purchase_lines_tb_purchase_orders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalTable: "tb_purchase_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tb_stock_movements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsOut = table.Column<bool>(type: "boolean", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    MovedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Note = table.Column<string>(type: "citext", maxLength: 200, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_stock_movements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_stock_movements_tb_inventory_items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "tb_inventory_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_stock_movements_tb_purchase_orders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalTable: "tb_purchase_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_stock_movements_tb_stock_batches_BatchId",
                        column: x => x.BatchId,
                        principalTable: "tb_stock_batches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_booking_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestId = table.Column<Guid>(type: "uuid", nullable: true),
                    PackageId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_booking_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_booking_items_tb_bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "tb_bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tb_booking_items_tb_packages_PackageId",
                        column: x => x.PackageId,
                        principalTable: "tb_packages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_booking_items_tb_tests_TestId",
                        column: x => x.TestId,
                        principalTable: "tb_tests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_package_tests",
                columns: table => new
                {
                    PackageId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_package_tests", x => new { x.PackageId, x.TestId });
                    table.ForeignKey(
                        name: "FK_tb_package_tests_tb_packages_PackageId",
                        column: x => x.PackageId,
                        principalTable: "tb_packages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_tb_package_tests_tb_tests_TestId",
                        column: x => x.TestId,
                        principalTable: "tb_tests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_test_parameters",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "citext", maxLength: 100, nullable: false),
                    Unit = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    CriticalLow = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    CriticalHigh = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_test_parameters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_test_parameters_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_test_parameters_tb_tests_TestId",
                        column: x => x.TestId,
                        principalTable: "tb_tests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_test_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Code = table.Column<string>(type: "citext", maxLength: 30, nullable: false),
                    TestId = table.Column<Guid>(type: "uuid", nullable: false),
                    TestCode = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    TestName = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    SampleType = table.Column<string>(type: "citext", maxLength: 50, nullable: false),
                    Container = table.Column<string>(type: "citext", maxLength: 100, nullable: true),
                    DueHours = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "citext", maxLength: 20, nullable: false),
                    Priority = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    PriorityRank = table.Column<int>(type: "integer", nullable: false),
                    SampleId = table.Column<Guid>(type: "uuid", nullable: true),
                    TechnicianId = table.Column<Guid>(type: "uuid", nullable: true),
                    Attempt = table.Column<int>(type: "integer", nullable: false),
                    Remarks = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    EnteredBy = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    EnteredOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VerifiedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    VerifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VerifierRemarks = table.Column<string>(type: "citext", maxLength: 500, nullable: true),
                    ApprovedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: true),
                    ApprovedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReportVersion = table.Column<int>(type: "integer", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_test_orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_test_orders_tb_bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "tb_bookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_test_orders_tb_samples_SampleId",
                        column: x => x.SampleId,
                        principalTable: "tb_samples",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_test_orders_tb_tests_TestId",
                        column: x => x.TestId,
                        principalTable: "tb_tests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_test_orders_tb_users_TechnicianId",
                        column: x => x.TechnicianId,
                        principalTable: "tb_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_reference_ranges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParameterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Gender = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    AgeFrom = table.Column<int>(type: "integer", nullable: false),
                    AgeTo = table.Column<int>(type: "integer", nullable: true),
                    AgeUnit = table.Column<string>(type: "citext", maxLength: 10, nullable: false),
                    MinValue = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    MaxValue = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    CriticalLow = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    CriticalHigh = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_reference_ranges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_reference_ranges_tb_companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "tb_companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tb_reference_ranges_tb_test_parameters_ParameterId",
                        column: x => x.ParameterId,
                        principalTable: "tb_test_parameters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_retests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Attempt = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "citext", maxLength: 300, nullable: false),
                    RequestedBy = table.Column<string>(type: "citext", maxLength: 256, nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_retests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_retests_tb_test_orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "tb_test_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tb_test_results",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    Attempt = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    ParameterId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "citext", maxLength: 150, nullable: false),
                    Unit = table.Column<string>(type: "citext", maxLength: 30, nullable: true),
                    Value = table.Column<string>(type: "citext", maxLength: 500, nullable: false),
                    Flag = table.Column<string>(type: "citext", maxLength: 20, nullable: true),
                    RangeText = table.Column<string>(type: "citext", maxLength: 60, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "citext", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<string>(type: "citext", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tb_test_results", x => x.Id);
                    table.ForeignKey(
                        name: "FK_tb_test_results_tb_test_orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "tb_test_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tb_audit_logs_CompanyId_Id",
                table: "tb_audit_logs",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_tb_booking_items_BookingId",
                table: "tb_booking_items",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_booking_items_PackageId",
                table: "tb_booking_items",
                column: "PackageId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_booking_items_TestId",
                table: "tb_booking_items",
                column: "TestId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_bookings_CompanyId_BookingDate",
                table: "tb_bookings",
                columns: new[] { "CompanyId", "BookingDate" });

            migrationBuilder.CreateIndex(
                name: "IX_tb_bookings_CompanyId_Number",
                table: "tb_bookings",
                columns: new[] { "CompanyId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_bookings_DoctorId",
                table: "tb_bookings",
                column: "DoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_bookings_PatientId",
                table: "tb_bookings",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_companies_Labin",
                table: "tb_companies",
                column: "Labin",
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_doctors_CompanyId_MobileNo_Name",
                table: "tb_doctors",
                columns: new[] { "CompanyId", "MobileNo", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_inventory_items_CompanyId_Code",
                table: "tb_inventory_items",
                columns: new[] { "CompanyId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_lab_settings_CompanyId",
                table: "tb_lab_settings",
                column: "CompanyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_otp_codes_Email_Purpose_CreatedOn",
                table: "tb_otp_codes",
                columns: new[] { "Email", "Purpose", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_tb_otp_codes_UserId",
                table: "tb_otp_codes",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_otp_codes_UserId_Purpose_Unconsumed",
                table: "tb_otp_codes",
                columns: new[] { "UserId", "Purpose" },
                unique: true,
                filter: "\"ConsumedOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_tb_package_tests_TestId",
                table: "tb_package_tests",
                column: "TestId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_packages_CompanyId_Code",
                table: "tb_packages",
                columns: new[] { "CompanyId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_packages_CompanyId_Name",
                table: "tb_packages",
                columns: new[] { "CompanyId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_patients_CompanyId_MobileNo_FirstName_LastName",
                table: "tb_patients",
                columns: new[] { "CompanyId", "MobileNo", "FirstName", "LastName" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_patients_CompanyId_Number",
                table: "tb_patients",
                columns: new[] { "CompanyId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_payments_BookingId_Sequence",
                table: "tb_payments",
                columns: new[] { "BookingId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_payments_CompanyId_PaidOn",
                table: "tb_payments",
                columns: new[] { "CompanyId", "PaidOn" });

            migrationBuilder.CreateIndex(
                name: "IX_tb_pending_signups_Email_CreatedOn",
                table: "tb_pending_signups",
                columns: new[] { "Email", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_tb_pending_signups_Email_Open",
                table: "tb_pending_signups",
                column: "Email",
                unique: true,
                filter: "\"ConsumedOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_tb_pending_signups_MobileNo",
                table: "tb_pending_signups",
                column: "MobileNo");

            migrationBuilder.CreateIndex(
                name: "IX_tb_purchase_lines_ItemId",
                table: "tb_purchase_lines",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_purchase_lines_PurchaseOrderId",
                table: "tb_purchase_lines",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_purchase_orders_CompanyId_Number",
                table: "tb_purchase_orders",
                columns: new[] { "CompanyId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_purchase_orders_SupplierId",
                table: "tb_purchase_orders",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_reference_ranges_CompanyId",
                table: "tb_reference_ranges",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_reference_ranges_ParameterId_Gender_AgeUnit_AgeFrom",
                table: "tb_reference_ranges",
                columns: new[] { "ParameterId", "Gender", "AgeUnit", "AgeFrom" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_refresh_tokens_TokenHash",
                table: "tb_refresh_tokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_refresh_tokens_UserId_RevokedOn",
                table: "tb_refresh_tokens",
                columns: new[] { "UserId", "RevokedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_tb_report_templates_CategoryId",
                table: "tb_report_templates",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_report_templates_CompanyId_Name",
                table: "tb_report_templates",
                columns: new[] { "CompanyId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_retests_OrderId_Attempt",
                table: "tb_retests",
                columns: new[] { "OrderId", "Attempt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_samples_BookingId_Sequence",
                table: "tb_samples",
                columns: new[] { "BookingId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_samples_CompanyId_Code",
                table: "tb_samples",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_stock_batches_ItemId_BatchNumber",
                table: "tb_stock_batches",
                columns: new[] { "ItemId", "BatchNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_stock_movements_BatchId",
                table: "tb_stock_movements",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_stock_movements_CompanyId_MovedOn",
                table: "tb_stock_movements",
                columns: new[] { "CompanyId", "MovedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_tb_stock_movements_ItemId",
                table: "tb_stock_movements",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_stock_movements_PurchaseOrderId",
                table: "tb_stock_movements",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_suppliers_CompanyId_Name",
                table: "tb_suppliers",
                columns: new[] { "CompanyId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_categories_CompanyId_Code",
                table: "tb_test_categories",
                columns: new[] { "CompanyId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_categories_CompanyId_Name",
                table: "tb_test_categories",
                columns: new[] { "CompanyId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_orders_BookingId_Sequence",
                table: "tb_test_orders",
                columns: new[] { "BookingId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_orders_CompanyId_Status",
                table: "tb_test_orders",
                columns: new[] { "CompanyId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_orders_SampleId",
                table: "tb_test_orders",
                column: "SampleId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_orders_TechnicianId",
                table: "tb_test_orders",
                column: "TechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_orders_TestId",
                table: "tb_test_orders",
                column: "TestId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_parameters_CompanyId",
                table: "tb_test_parameters",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_parameters_TestId_Name",
                table: "tb_test_parameters",
                columns: new[] { "TestId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_test_results_OrderId_Attempt_Position",
                table: "tb_test_results",
                columns: new[] { "OrderId", "Attempt", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tb_tests_CategoryId",
                table: "tb_tests",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_tests_CompanyId_Code",
                table: "tb_tests",
                columns: new[] { "CompanyId", "Code" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_tests_CompanyId_Name",
                table: "tb_tests",
                columns: new[] { "CompanyId", "Name" },
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_users_CompanyId",
                table: "tb_users",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_tb_users_Email",
                table: "tb_users",
                column: "Email",
                unique: true,
                filter: "\"IsDeleted\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_tb_users_MobileNo",
                table: "tb_users",
                column: "MobileNo",
                unique: true,
                filter: "\"MobileNo\" IS NOT NULL AND \"IsDeleted\" = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "tb_audit_logs");

            migrationBuilder.DropTable(
                name: "tb_booking_items");

            migrationBuilder.DropTable(
                name: "tb_lab_settings");

            migrationBuilder.DropTable(
                name: "tb_otp_codes");

            migrationBuilder.DropTable(
                name: "tb_package_tests");

            migrationBuilder.DropTable(
                name: "tb_payments");

            migrationBuilder.DropTable(
                name: "tb_pending_signups");

            migrationBuilder.DropTable(
                name: "tb_purchase_lines");

            migrationBuilder.DropTable(
                name: "tb_reference_ranges");

            migrationBuilder.DropTable(
                name: "tb_refresh_tokens");

            migrationBuilder.DropTable(
                name: "tb_report_templates");

            migrationBuilder.DropTable(
                name: "tb_retests");

            migrationBuilder.DropTable(
                name: "tb_stock_movements");

            migrationBuilder.DropTable(
                name: "tb_test_results");

            migrationBuilder.DropTable(
                name: "tb_packages");

            migrationBuilder.DropTable(
                name: "tb_test_parameters");

            migrationBuilder.DropTable(
                name: "tb_purchase_orders");

            migrationBuilder.DropTable(
                name: "tb_stock_batches");

            migrationBuilder.DropTable(
                name: "tb_test_orders");

            migrationBuilder.DropTable(
                name: "tb_suppliers");

            migrationBuilder.DropTable(
                name: "tb_inventory_items");

            migrationBuilder.DropTable(
                name: "tb_samples");

            migrationBuilder.DropTable(
                name: "tb_tests");

            migrationBuilder.DropTable(
                name: "tb_users");

            migrationBuilder.DropTable(
                name: "tb_bookings");

            migrationBuilder.DropTable(
                name: "tb_test_categories");

            migrationBuilder.DropTable(
                name: "tb_doctors");

            migrationBuilder.DropTable(
                name: "tb_patients");

            migrationBuilder.DropTable(
                name: "tb_companies");
        }
    }
}
