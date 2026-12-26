using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Quality.Migrations
{
    /// <inheritdoc />
    public partial class PolicyFiles092 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PolicyReminderDays",
                schema: "quality",
                table: "Settings",
                type: "int",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<string>(
                name: "PolicyReminderEmail",
                schema: "quality",
                table: "Settings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "PolicyReminderSentOn",
                schema: "quality",
                table: "Settings",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Area",
                schema: "quality",
                table: "Policies",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CurrentVersionId",
                schema: "quality",
                table: "Policies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kind",
                schema: "quality",
                table: "Policies",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Policy");

            migrationBuilder.AddColumn<bool>(
                name: "ManagersOnly",
                schema: "quality",
                table: "Policies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ReviewMonths",
                schema: "quality",
                table: "Policies",
                type: "int",
                nullable: false,
                defaultValue: 24);

            migrationBuilder.CreateTable(
                name: "PolicyReviews",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    On = table.Column<DateOnly>(type: "date", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NeedsChange = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NextReviewBy = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PolicyReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PolicyReviews_Policies_DocumentId",
                        column: x => x.DocumentId,
                        principalSchema: "quality",
                        principalTable: "Policies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PolicyVersions",
                schema: "quality",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    SearchText = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    TextStatus = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TextAttempts = table.Column<int>(type: "int", nullable: false),
                    ChangeNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UploadedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApprovedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ApprovedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ApprovedBefore = table.Column<bool>(type: "bit", nullable: false),
                    DecidedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PolicyVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PolicyVersions_Policies_DocumentId",
                        column: x => x.DocumentId,
                        principalSchema: "quality",
                        principalTable: "Policies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PolicyReviews_DocumentId_On",
                schema: "quality",
                table: "PolicyReviews",
                columns: new[] { "DocumentId", "On" });

            migrationBuilder.CreateIndex(
                name: "IX_PolicyVersions_DocumentId_Status",
                schema: "quality",
                table: "PolicyVersions",
                columns: new[] { "DocumentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PolicyVersions_TextStatus",
                schema: "quality",
                table: "PolicyVersions",
                column: "TextStatus");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PolicyReviews",
                schema: "quality");

            migrationBuilder.DropTable(
                name: "PolicyVersions",
                schema: "quality");

            migrationBuilder.DropColumn(
                name: "PolicyReminderDays",
                schema: "quality",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "PolicyReminderEmail",
                schema: "quality",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "PolicyReminderSentOn",
                schema: "quality",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "Area",
                schema: "quality",
                table: "Policies");

            migrationBuilder.DropColumn(
                name: "CurrentVersionId",
                schema: "quality",
                table: "Policies");

            migrationBuilder.DropColumn(
                name: "Kind",
                schema: "quality",
                table: "Policies");

            migrationBuilder.DropColumn(
                name: "ManagersOnly",
                schema: "quality",
                table: "Policies");

            migrationBuilder.DropColumn(
                name: "ReviewMonths",
                schema: "quality",
                table: "Policies");
        }
    }
}
