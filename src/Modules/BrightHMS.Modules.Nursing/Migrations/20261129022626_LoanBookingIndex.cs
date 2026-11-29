using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightHMS.Modules.Nursing.Migrations
{
    /// <inheritdoc />
    public partial class LoanBookingIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Loans_BookingId",
                schema: "nursing",
                table: "Loans",
                column: "BookingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Loans_BookingId",
                schema: "nursing",
                table: "Loans");
        }
    }
}
