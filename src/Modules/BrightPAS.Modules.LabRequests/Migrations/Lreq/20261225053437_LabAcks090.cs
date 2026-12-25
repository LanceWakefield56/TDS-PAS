using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.LabRequests.Migrations.Lreq
{
    /// <inheritdoc />
    public partial class LabAcks090 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Ack",
                schema: "lreq",
                table: "Requests",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AckAt",
                schema: "lreq",
                table: "Requests",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AckText",
                schema: "lreq",
                table: "Requests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ControlId",
                schema: "lreq",
                table: "Requests",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AckFolder",
                schema: "lreq",
                table: "Destinations",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Requests_ControlId",
                schema: "lreq",
                table: "Requests",
                column: "ControlId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Requests_ControlId",
                schema: "lreq",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "Ack",
                schema: "lreq",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "AckAt",
                schema: "lreq",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "AckText",
                schema: "lreq",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "ControlId",
                schema: "lreq",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "AckFolder",
                schema: "lreq",
                table: "Destinations");
        }
    }
}
