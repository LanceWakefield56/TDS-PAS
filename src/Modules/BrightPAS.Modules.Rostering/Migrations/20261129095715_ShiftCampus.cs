using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Rostering.Migrations
{
    /// <inheritdoc />
    public partial class ShiftCampus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SiteId",
                schema: "roster",
                table: "Templates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SiteId",
                schema: "roster",
                table: "Shifts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Templates_SiteId",
                schema: "roster",
                table: "Templates",
                column: "SiteId");

            migrationBuilder.CreateIndex(
                name: "IX_Shifts_SiteId",
                schema: "roster",
                table: "Shifts",
                column: "SiteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Templates_SiteId",
                schema: "roster",
                table: "Templates");

            migrationBuilder.DropIndex(
                name: "IX_Shifts_SiteId",
                schema: "roster",
                table: "Shifts");

            migrationBuilder.DropColumn(
                name: "SiteId",
                schema: "roster",
                table: "Templates");

            migrationBuilder.DropColumn(
                name: "SiteId",
                schema: "roster",
                table: "Shifts");
        }
    }
}
