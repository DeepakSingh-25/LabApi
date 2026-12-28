using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lab.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveToDbo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.RenameTable(
                name: "tb_users",
                schema: "lab",
                newName: "tb_users",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "tb_otp_codes",
                schema: "lab",
                newName: "tb_otp_codes",
                newSchema: "dbo");

            migrationBuilder.RenameTable(
                name: "tb_companies",
                schema: "lab",
                newName: "tb_companies",
                newSchema: "dbo");

            // lab schema khali ho gaya to hata do
            migrationBuilder.Sql(
                "IF SCHEMA_ID(N'lab') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.objects WHERE schema_id = SCHEMA_ID(N'lab')) EXEC(N'DROP SCHEMA [lab]');");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "lab");

            migrationBuilder.RenameTable(
                name: "tb_users",
                schema: "dbo",
                newName: "tb_users",
                newSchema: "lab");

            migrationBuilder.RenameTable(
                name: "tb_otp_codes",
                schema: "dbo",
                newName: "tb_otp_codes",
                newSchema: "lab");

            migrationBuilder.RenameTable(
                name: "tb_companies",
                schema: "dbo",
                newName: "tb_companies",
                newSchema: "lab");
        }
    }
}
