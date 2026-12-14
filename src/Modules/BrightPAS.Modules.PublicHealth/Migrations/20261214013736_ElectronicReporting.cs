using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.PublicHealth.Migrations
{
    /// <inheritdoc />
    public partial class ElectronicReporting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AutoFromLabs",
                schema: "ph",
                table: "Settings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ElectronicFormat",
                schema: "ph",
                table: "Settings",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "HL7v2");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LabsScannedAt",
                schema: "ph",
                table: "Settings",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source",
                schema: "ph",
                table: "Notifications",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "Clinician");

            migrationBuilder.AddColumn<string>(
                name: "SourceRef",
                schema: "ph",
                table: "Notifications",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "ph",
                table: "Settings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AutoFromLabs", "ElectronicFormat", "LabsScannedAt" },
                values: new object[] { false, "HL7v2", null });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_SourceRef",
                schema: "ph",
                table: "Notifications",
                column: "SourceRef");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_SourceRef",
                schema: "ph",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "AutoFromLabs",
                schema: "ph",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "ElectronicFormat",
                schema: "ph",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "LabsScannedAt",
                schema: "ph",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "Source",
                schema: "ph",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "SourceRef",
                schema: "ph",
                table: "Notifications");
        }
    }
}
