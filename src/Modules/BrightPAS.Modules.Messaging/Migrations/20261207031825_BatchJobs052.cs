using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Messaging.Migrations
{
    /// <inheritdoc />
    public partial class BatchJobs052 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BatchJobs",
                schema: "msg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SourceKind = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ConnectionInterfaceId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SqlText = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    FolderPath = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    FileFormat = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    MappingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DestinationInterfaceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OneFile = table.Column<bool>(type: "bit", nullable: false),
                    EveryMinutes = table.Column<int>(type: "int", nullable: true),
                    DailyAt = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    NextRunAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastRunAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastStatus = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatchJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BatchRuns",
                schema: "msg",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowsRead = table.Column<int>(type: "int", nullable: false),
                    RowsSent = table.Column<int>(type: "int", nullable: false),
                    RowsRejected = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    StartedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BatchRuns", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BatchJobs_IsActive_NextRunAt",
                schema: "msg",
                table: "BatchJobs",
                columns: new[] { "IsActive", "NextRunAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BatchRuns_JobId_StartedAt",
                schema: "msg",
                table: "BatchRuns",
                columns: new[] { "JobId", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BatchJobs",
                schema: "msg");

            migrationBuilder.DropTable(
                name: "BatchRuns",
                schema: "msg");
        }
    }
}
