using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPas.Accounting.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class CreditsAndEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreditForId",
                schema: "accounting",
                table: "Documents",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailedTo",
                schema: "accounting",
                table: "Documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailedUtc",
                schema: "accounting",
                table: "Documents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NextCreditNumber",
                schema: "accounting",
                table: "Companies",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "Mail",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Host = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Port = table.Column<int>(type: "int", nullable: false),
                    Security = table.Column<int>(type: "int", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Password = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    FromAddress = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CopyToSelf = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mail", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Mail",
                schema: "accounting");

            migrationBuilder.DropColumn(
                name: "CreditForId",
                schema: "accounting",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "EmailedTo",
                schema: "accounting",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "EmailedUtc",
                schema: "accounting",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "NextCreditNumber",
                schema: "accounting",
                table: "Companies");
        }
    }
}
