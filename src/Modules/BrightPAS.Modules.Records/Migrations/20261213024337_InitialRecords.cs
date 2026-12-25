using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Records.Migrations
{
    /// <inheritdoc />
    public partial class InitialRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rec");

            migrationBuilder.CreateTable(
                name: "CoverSheets",
                schema: "rec",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UsedByItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoverSheets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Downtimes",
                schema: "rec",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ReadOnly = table.Column<bool>(type: "bit", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Downtimes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Reviews",
                schema: "rec",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastContact = table.Column<DateOnly>(type: "date", nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Rule = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    KeepUntil = table.Column<DateOnly>(type: "date", nullable: true),
                    ArchiveSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ArchivedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RequestedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DestroyedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Register = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reviews", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Rules",
                schema: "rec",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Country = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Basis = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Years = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ScanItems",
                schema: "rec",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CoverCode = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReceivedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DoneAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DoneBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScanItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "rec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    ScanFolder = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    PackMinutes = table.Column<int>(type: "int", nullable: false),
                    PackFolder = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    PackKeep = table.Column<int>(type: "int", nullable: false),
                    PackPassword = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    LastPackAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastPackFile = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    LastPackError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DestructionAllowed = table.Column<bool>(type: "bit", nullable: false),
                    LastReviewAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RecoveryItems",
                schema: "rec",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DowntimeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    What = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    AddedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AddedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DoneAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DoneBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecoveryItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecoveryItems_Downtimes_DowntimeId",
                        column: x => x.DowntimeId,
                        principalSchema: "rec",
                        principalTable: "Downtimes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "rec",
                table: "Settings",
                columns: new[] { "Id", "DestructionAllowed", "LastPackAt", "LastPackError", "LastPackFile", "LastReviewAt", "PackFolder", "PackKeep", "PackMinutes", "PackPassword", "ScanFolder", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 1, false, null, null, null, null, null, 24, 0, null, null, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_CoverSheets_Code",
                schema: "rec",
                table: "CoverSheets",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CoverSheets_PatientId",
                schema: "rec",
                table: "CoverSheets",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Downtimes_StartedAt",
                schema: "rec",
                table: "Downtimes",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryItems_DowntimeId",
                schema: "rec",
                table: "RecoveryItems",
                column: "DowntimeId");

            migrationBuilder.CreateIndex(
                name: "IX_RecoveryItems_PatientId",
                schema: "rec",
                table: "RecoveryItems",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_PatientId",
                schema: "rec",
                table: "Reviews",
                column: "PatientId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_Status",
                schema: "rec",
                table: "Reviews",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Rules_Country",
                schema: "rec",
                table: "Rules",
                column: "Country");

            migrationBuilder.CreateIndex(
                name: "IX_ScanItems_PatientId",
                schema: "rec",
                table: "ScanItems",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_ScanItems_Sha256",
                schema: "rec",
                table: "ScanItems",
                column: "Sha256");

            migrationBuilder.CreateIndex(
                name: "IX_ScanItems_Status",
                schema: "rec",
                table: "ScanItems",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CoverSheets",
                schema: "rec");

            migrationBuilder.DropTable(
                name: "RecoveryItems",
                schema: "rec");

            migrationBuilder.DropTable(
                name: "Reviews",
                schema: "rec");

            migrationBuilder.DropTable(
                name: "Rules",
                schema: "rec");

            migrationBuilder.DropTable(
                name: "ScanItems",
                schema: "rec");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "rec");

            migrationBuilder.DropTable(
                name: "Downtimes",
                schema: "rec");
        }
    }
}
