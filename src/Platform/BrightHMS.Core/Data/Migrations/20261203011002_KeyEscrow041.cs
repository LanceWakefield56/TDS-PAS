using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightHMS.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class KeyEscrow041 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KeyEscrow",
                schema: "core",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    PublicKey = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Fingerprint = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    SetUpAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SetUpBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Sealed = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SealedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    KeyIds = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    KeyCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KeyEscrow", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KeyEscrow",
                schema: "core");
        }
    }
}
