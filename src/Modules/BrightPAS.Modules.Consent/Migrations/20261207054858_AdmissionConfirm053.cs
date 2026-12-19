using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Consent.Migrations
{
    /// <inheritdoc />
    public partial class AdmissionConfirm053 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdmissionItems",
                schema: "consent",
                table: "Settings",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "condition,options,risks,recovery,costs,who,tissue,questions");

            migrationBuilder.AddColumn<int>(
                name: "MinDaysBefore",
                schema: "consent",
                table: "Settings",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "RequireConfirmBeforeTheatre",
                schema: "consent",
                table: "Settings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AdmissionClinician",
                schema: "consent",
                table: "Consents",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AdmissionInterpreter",
                schema: "consent",
                table: "Consents",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AdmissionItemsCovered",
                schema: "consent",
                table: "Consents",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "AdmissionSignature",
                schema: "consent",
                table: "Consents",
                type: "varbinary(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AdmissionSignedOnPaper",
                schema: "consent",
                table: "Consents",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AdmissionSignerName",
                schema: "consent",
                table: "Consents",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AnaestheticConfirmedAt",
                schema: "consent",
                table: "Consents",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AnaestheticConfirmedBy",
                schema: "consent",
                table: "Consents",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AnaestheticNote",
                schema: "consent",
                table: "Consents",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AnaesthetistName",
                schema: "consent",
                table: "Consents",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ObserversAgreed",
                schema: "consent",
                table: "Consents",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TissueWish",
                schema: "consent",
                table: "Consents",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.UpdateData(
                schema: "consent",
                table: "Settings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AdmissionItems", "MinDaysBefore", "RequireConfirmBeforeTheatre" },
                values: new object[] { "condition,options,risks,recovery,costs,who,tissue,questions", 1, false });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdmissionItems",
                schema: "consent",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "MinDaysBefore",
                schema: "consent",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "RequireConfirmBeforeTheatre",
                schema: "consent",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "AdmissionClinician",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AdmissionInterpreter",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AdmissionItemsCovered",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AdmissionSignature",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AdmissionSignedOnPaper",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AdmissionSignerName",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AnaestheticConfirmedAt",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AnaestheticConfirmedBy",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AnaestheticNote",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "AnaesthetistName",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "ObserversAgreed",
                schema: "consent",
                table: "Consents");

            migrationBuilder.DropColumn(
                name: "TissueWish",
                schema: "consent",
                table: "Consents");
        }
    }
}
