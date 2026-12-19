using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Safety.Migrations.Safeguarding
{
    /// <inheritdoc />
    public partial class InitialSafeguarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sg");

            migrationBuilder.CreateTable(
                name: "Counter",
                schema: "sg",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Next = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Counter", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Restraints",
                schema: "sg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ward = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    LessRestrictiveTried = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    AuthorisedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DebriefAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Debrief = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DebriefBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Injury = table.Column<bool>(type: "bit", nullable: false),
                    StartedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Restraints", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Screenings",
                schema: "sg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Asked = table.Column<bool>(type: "bit", nullable: false),
                    NotAsked = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Disclosed = table.Column<bool>(type: "bit", nullable: false),
                    Risk = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Actions = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NotesCipher = table.Column<byte[]>(type: "varbinary(max)", maxLength: -1, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Screenings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "sg",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "Checks",
                schema: "sg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Breathing = table.Column<bool>(type: "bit", nullable: false),
                    Circulation = table.Column<bool>(type: "bit", nullable: false),
                    Comfort = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Checks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Checks_Restraints_EventId",
                        column: x => x.EventId,
                        principalSchema: "sg",
                        principalTable: "Restraints",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "sg",
                table: "Counter",
                columns: new[] { "Id", "Next" },
                values: new object[] { 1, 1 });

            migrationBuilder.CreateIndex(
                name: "IX_Checks_EventId",
                schema: "sg",
                table: "Checks",
                column: "EventId");

            migrationBuilder.CreateIndex(
                name: "IX_Restraints_Number",
                schema: "sg",
                table: "Restraints",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Restraints_StartedAt",
                schema: "sg",
                table: "Restraints",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Screenings_PatientId_At",
                schema: "sg",
                table: "Screenings",
                columns: new[] { "PatientId", "At" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Checks",
                schema: "sg");

            migrationBuilder.DropTable(
                name: "Counter",
                schema: "sg");

            migrationBuilder.DropTable(
                name: "Screenings",
                schema: "sg");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "sg");

            migrationBuilder.DropTable(
                name: "Restraints",
                schema: "sg");
        }
    }
}
