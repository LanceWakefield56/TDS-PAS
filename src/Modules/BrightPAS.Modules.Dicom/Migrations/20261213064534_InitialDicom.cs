using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Dicom.Migrations
{
    /// <inheritdoc />
    public partial class InitialDicom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dcm");

            migrationBuilder.CreateTable(
                name: "Activity",
                schema: "dcm",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Operation = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Party = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Ok = table.Column<bool>(type: "bit", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Activity", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Mpps",
                schema: "dcm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SopInstanceUid = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AccessionNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    StudyInstanceUid = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Modality = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    PatientId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Station = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Images = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mpps", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Nodes",
                schema: "dcm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AeTitle = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Host = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Port = table.Column<int>(type: "int", nullable: false),
                    UseTls = table.Column<bool>(type: "bit", nullable: false),
                    MaySend = table.Column<bool>(type: "bit", nullable: false),
                    MayQuery = table.Column<bool>(type: "bit", nullable: false),
                    MayRetrieve = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastEchoAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastEchoOk = table.Column<bool>(type: "bit", nullable: true),
                    LastEchoMessage = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Nodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "dcm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Enabled = table.Column<bool>(type: "bit", nullable: false),
                    AeTitle = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Port = table.Column<int>(type: "int", nullable: false),
                    Tls = table.Column<bool>(type: "bit", nullable: false),
                    Certificate = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DicomWeb = table.Column<bool>(type: "bit", nullable: false),
                    WorklistModalities = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.InsertData(
                schema: "dcm",
                table: "Settings",
                columns: new[] { "Id", "AeTitle", "Certificate", "DicomWeb", "Enabled", "Port", "Tls", "UpdatedAt", "UpdatedBy", "WorklistModalities" },
                values: new object[] { 1, "BRIGHTPAS", null, false, false, 11113, false, null, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_Activity_At",
                schema: "dcm",
                table: "Activity",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_Mpps_AccessionNumber",
                schema: "dcm",
                table: "Mpps",
                column: "AccessionNumber");

            migrationBuilder.CreateIndex(
                name: "IX_Mpps_RequestId",
                schema: "dcm",
                table: "Mpps",
                column: "RequestId");

            migrationBuilder.CreateIndex(
                name: "IX_Mpps_SopInstanceUid",
                schema: "dcm",
                table: "Mpps",
                column: "SopInstanceUid",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Mpps_StartedAt",
                schema: "dcm",
                table: "Mpps",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Nodes_AeTitle",
                schema: "dcm",
                table: "Nodes",
                column: "AeTitle",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Activity",
                schema: "dcm");

            migrationBuilder.DropTable(
                name: "Mpps",
                schema: "dcm");

            migrationBuilder.DropTable(
                name: "Nodes",
                schema: "dcm");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "dcm");
        }
    }
}
