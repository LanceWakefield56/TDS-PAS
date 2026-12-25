using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Studies.Migrations.TrialSafety
{
    /// <inheritdoc />
    public partial class Cioms090 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Method",
                schema: "tsaf",
                table: "Reports",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Recipient",
                schema: "tsaf",
                table: "Reports",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Concomitant",
                schema: "tsaf",
                table: "Events",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Dechallenge",
                schema: "tsaf",
                table: "Events",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Dose",
                schema: "tsaf",
                table: "Events",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "History",
                schema: "tsaf",
                table: "Events",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Indication",
                schema: "tsaf",
                table: "Events",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Rechallenge",
                schema: "tsaf",
                table: "Events",
                type: "nvarchar(14)",
                maxLength: 14,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Route",
                schema: "tsaf",
                table: "Events",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SuspectDrug",
                schema: "tsaf",
                table: "Events",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "TherapyFrom",
                schema: "tsaf",
                table: "Events",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "TherapyTo",
                schema: "tsaf",
                table: "Events",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Method",
                schema: "tsaf",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "Recipient",
                schema: "tsaf",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "Concomitant",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Dechallenge",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Dose",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "History",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Indication",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Rechallenge",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "Route",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "SuspectDrug",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "TherapyFrom",
                schema: "tsaf",
                table: "Events");

            migrationBuilder.DropColumn(
                name: "TherapyTo",
                schema: "tsaf",
                table: "Events");
        }
    }
}
