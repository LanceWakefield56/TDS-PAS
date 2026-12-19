using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Interop.Migrations.Terminology
{
    /// <inheritdoc />
    public partial class InitialTerminology : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "term");

            migrationBuilder.CreateTable(
                name: "Systems",
                schema: "term",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Uri = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Version = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IsDemo = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Systems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ValueSets",
                schema: "term",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValueSets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Concepts",
                schema: "term",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SystemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Display = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Parent = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Concepts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Concepts_Systems_SystemId",
                        column: x => x.SystemId,
                        principalSchema: "term",
                        principalTable: "Systems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Maps",
                schema: "term",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromSystemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ToSystemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Relationship = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Maps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Maps_Systems_FromSystemId",
                        column: x => x.FromSystemId,
                        principalSchema: "term",
                        principalTable: "Systems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Maps_Systems_ToSystemId",
                        column: x => x.ToSystemId,
                        principalSchema: "term",
                        principalTable: "Systems",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Members",
                schema: "term",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ValueSetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SystemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Members_Systems_SystemId",
                        column: x => x.SystemId,
                        principalSchema: "term",
                        principalTable: "Systems",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Members_ValueSets_ValueSetId",
                        column: x => x.ValueSetId,
                        principalSchema: "term",
                        principalTable: "ValueSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Concepts_SystemId_Code",
                schema: "term",
                table: "Concepts",
                columns: new[] { "SystemId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Concepts_SystemId_Display",
                schema: "term",
                table: "Concepts",
                columns: new[] { "SystemId", "Display" });

            migrationBuilder.CreateIndex(
                name: "IX_Concepts_SystemId_Parent",
                schema: "term",
                table: "Concepts",
                columns: new[] { "SystemId", "Parent" });

            migrationBuilder.CreateIndex(
                name: "IX_Maps_FromSystemId_FromCode_ToSystemId_ToCode",
                schema: "term",
                table: "Maps",
                columns: new[] { "FromSystemId", "FromCode", "ToSystemId", "ToCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Maps_ToSystemId",
                schema: "term",
                table: "Maps",
                column: "ToSystemId");

            migrationBuilder.CreateIndex(
                name: "IX_Members_SystemId",
                schema: "term",
                table: "Members",
                column: "SystemId");

            migrationBuilder.CreateIndex(
                name: "IX_Members_ValueSetId_SystemId_Code",
                schema: "term",
                table: "Members",
                columns: new[] { "ValueSetId", "SystemId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Systems_Code",
                schema: "term",
                table: "Systems",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ValueSets_Name",
                schema: "term",
                table: "ValueSets",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Concepts",
                schema: "term");

            migrationBuilder.DropTable(
                name: "Maps",
                schema: "term");

            migrationBuilder.DropTable(
                name: "Members",
                schema: "term");

            migrationBuilder.DropTable(
                name: "Systems",
                schema: "term");

            migrationBuilder.DropTable(
                name: "ValueSets",
                schema: "term");
        }
    }
}
