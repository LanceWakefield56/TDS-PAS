using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BrightHMS.Modules.Rostering.Migrations
{
    /// <inheritdoc />
    public partial class RosterRoles040 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RosterRoleId",
                schema: "roster",
                table: "Templates",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DefaultRosterRoleId",
                schema: "roster",
                table: "Staff",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RosterRoleId",
                schema: "roster",
                table: "Shifts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Roles",
                schema: "roster",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "roster",
                table: "Roles",
                columns: new[] { "Id", "IsActive", "Name", "SortOrder" },
                values: new object[,]
                {
                    { new Guid("6f1d1a10-0400-4000-8000-000000000001"), true, "Scrub Nurse", 10 },
                    { new Guid("6f1d1a10-0400-4000-8000-000000000002"), true, "Circulating Nurse", 20 },
                    { new Guid("6f1d1a10-0400-4000-8000-000000000003"), true, "Surgeon", 30 },
                    { new Guid("6f1d1a10-0400-4000-8000-000000000004"), true, "Anaesthetist", 40 },
                    { new Guid("6f1d1a10-0400-4000-8000-000000000005"), true, "Recovery Nurse", 50 },
                    { new Guid("6f1d1a10-0400-4000-8000-000000000006"), true, "Anaesthetic Technician", 60 },
                    { new Guid("6f1d1a10-0400-4000-8000-000000000007"), true, "Specialist Nurse", 70 },
                    { new Guid("6f1d1a10-0400-4000-8000-000000000008"), true, "Specialist", 80 },
                    { new Guid("6f1d1a10-0400-4000-8000-000000000009"), true, "CSSD Technician", 90 },
                    { new Guid("6f1d1a10-0400-4000-8000-00000000000a"), true, "Admin", 100 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Templates_RosterRoleId",
                schema: "roster",
                table: "Templates",
                column: "RosterRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Staff_DefaultRosterRoleId",
                schema: "roster",
                table: "Staff",
                column: "DefaultRosterRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Shifts_RosterRoleId",
                schema: "roster",
                table: "Shifts",
                column: "RosterRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Name",
                schema: "roster",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Shifts_Roles_RosterRoleId",
                schema: "roster",
                table: "Shifts",
                column: "RosterRoleId",
                principalSchema: "roster",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Staff_Roles_DefaultRosterRoleId",
                schema: "roster",
                table: "Staff",
                column: "DefaultRosterRoleId",
                principalSchema: "roster",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Templates_Roles_RosterRoleId",
                schema: "roster",
                table: "Templates",
                column: "RosterRoleId",
                principalSchema: "roster",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // 0.40.0 upgrade: existing staff get a default roster role from their staff type (nurses are left for the roster manager to choose:
            // scrub, circulating, recovery or specialist).
            migrationBuilder.Sql(@"EXEC(N'UPDATE [roster].[Staff] SET [DefaultRosterRoleId] = CASE [Role]
                WHEN ''AnaestheticTechnician'' THEN ''6f1d1a10-0400-4000-8000-000000000006''
                WHEN ''Cssd'' THEN ''6f1d1a10-0400-4000-8000-000000000009''
                WHEN ''Reception'' THEN ''6f1d1a10-0400-4000-8000-00000000000a''
                WHEN ''Administration'' THEN ''6f1d1a10-0400-4000-8000-00000000000a'' END
              WHERE [DefaultRosterRoleId] IS NULL AND [Role] IN (''AnaestheticTechnician'', ''Cssd'', ''Reception'', ''Administration'')')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Shifts_Roles_RosterRoleId",
                schema: "roster",
                table: "Shifts");

            migrationBuilder.DropForeignKey(
                name: "FK_Staff_Roles_DefaultRosterRoleId",
                schema: "roster",
                table: "Staff");

            migrationBuilder.DropForeignKey(
                name: "FK_Templates_Roles_RosterRoleId",
                schema: "roster",
                table: "Templates");

            migrationBuilder.DropTable(
                name: "Roles",
                schema: "roster");

            migrationBuilder.DropIndex(
                name: "IX_Templates_RosterRoleId",
                schema: "roster",
                table: "Templates");

            migrationBuilder.DropIndex(
                name: "IX_Staff_DefaultRosterRoleId",
                schema: "roster",
                table: "Staff");

            migrationBuilder.DropIndex(
                name: "IX_Shifts_RosterRoleId",
                schema: "roster",
                table: "Shifts");

            migrationBuilder.DropColumn(
                name: "RosterRoleId",
                schema: "roster",
                table: "Templates");

            migrationBuilder.DropColumn(
                name: "DefaultRosterRoleId",
                schema: "roster",
                table: "Staff");

            migrationBuilder.DropColumn(
                name: "RosterRoleId",
                schema: "roster",
                table: "Shifts");
        }
    }
}
