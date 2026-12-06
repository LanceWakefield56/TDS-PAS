using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPAS.Modules.Nursing.Migrations
{
    /// <inheritdoc />
    public partial class InitialNursing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "nursing");

            migrationBuilder.CreateTable(
                name: "Diets",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Diet = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Extras = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Drink = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NilByMouth = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OrderedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OrderedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ServedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ServedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Diets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Discharges",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpectedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ExtraCare = table.Column<bool>(type: "bit", nullable: false),
                    DelayReason = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    DelayNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Discharges", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Handover",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Area = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Situation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Background = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Assessment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Recommendation = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Ongoing = table.Column<bool>(type: "bit", nullable: false),
                    WrittenAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    WrittenBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AcknowledgedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AcknowledgedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Handover", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ItemTypes",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RenewMonths = table.Column<int>(type: "int", nullable: true),
                    RequiredFor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Skill = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LoanItems",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    AssetTag = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    WithdrawnReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    WithdrawnAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    WithdrawnBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoanItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Settings",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    TheatreNurses = table.Column<int>(type: "int", nullable: false),
                    AnaestheticTechnicians = table.Column<int>(type: "int", nullable: false),
                    Stage1PatientsPerNurse = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    SedationPatientsPerNurse = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    WardPatientsPerNurse = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    AdmitMinutesBefore = table.Column<int>(type: "int", nullable: false),
                    Stage1MinutesGeneral = table.Column<int>(type: "int", nullable: false),
                    Stage1MinutesRegional = table.Column<int>(type: "int", nullable: false),
                    Stage1MinutesSedation = table.Column<int>(type: "int", nullable: false),
                    Stage1MinutesLocal = table.Column<int>(type: "int", nullable: false),
                    Stage2MinutesGeneral = table.Column<int>(type: "int", nullable: false),
                    Stage2MinutesRegional = table.Column<int>(type: "int", nullable: false),
                    Stage2MinutesSedation = table.Column<int>(type: "int", nullable: false),
                    Stage2MinutesLocal = table.Column<int>(type: "int", nullable: false),
                    ExtraCareAge = table.Column<int>(type: "int", nullable: false),
                    ExtraCareFactor = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    MinimumNurses = table.Column<int>(type: "int", nullable: false),
                    WardPlaces = table.Column<int>(type: "int", nullable: false),
                    LateDischargeMinutes = table.Column<int>(type: "int", nullable: false),
                    DietOrderRequired = table.Column<bool>(type: "bit", nullable: false),
                    DueSoonDays = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffHealth",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Details = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    FollowUpOn = table.Column<DateOnly>(type: "date", nullable: true),
                    ClosedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffHealth", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Templates",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Match = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Templates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StaffItems",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StaffId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AchievedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Hours = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Cost = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StaffItems_ItemTypes_TypeId",
                        column: x => x.TypeId,
                        principalSchema: "nursing",
                        principalTable: "ItemTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Loans",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LoanedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LoanedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DueBack = table.Column<DateOnly>(type: "date", nullable: true),
                    ReturnedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReturnedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReturnCondition = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Loans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Loans_LoanItems_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "nursing",
                        principalTable: "LoanItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Pathways",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StopReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pathways", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pathways_Templates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "nursing",
                        principalTable: "Templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Steps",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Phase = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Required = table.Column<bool>(type: "bit", nullable: false),
                    PatientText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PolicyLink = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Steps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Steps_Templates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "nursing",
                        principalTable: "Templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Entries",
                schema: "nursing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientPathwayId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StepId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AddedText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VarianceCause = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    By = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Entries_Pathways_PatientPathwayId",
                        column: x => x.PatientPathwayId,
                        principalSchema: "nursing",
                        principalTable: "Pathways",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Diets_BookingId",
                schema: "nursing",
                table: "Diets",
                column: "BookingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Diets_PatientId",
                schema: "nursing",
                table: "Diets",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Discharges_BookingId",
                schema: "nursing",
                table: "Discharges",
                column: "BookingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Discharges_PatientId",
                schema: "nursing",
                table: "Discharges",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Entries_PatientPathwayId",
                schema: "nursing",
                table: "Entries",
                column: "PatientPathwayId");

            migrationBuilder.CreateIndex(
                name: "IX_Handover_BookingId",
                schema: "nursing",
                table: "Handover",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_Handover_Date",
                schema: "nursing",
                table: "Handover",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_Handover_PatientId",
                schema: "nursing",
                table: "Handover",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_ItemTypes_Name",
                schema: "nursing",
                table: "ItemTypes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoanItems_AssetTag",
                schema: "nursing",
                table: "LoanItems",
                column: "AssetTag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Loans_ItemId",
                schema: "nursing",
                table: "Loans",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Loans_PatientId",
                schema: "nursing",
                table: "Loans",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Pathways_BookingId",
                schema: "nursing",
                table: "Pathways",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_Pathways_PatientId",
                schema: "nursing",
                table: "Pathways",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_Pathways_TemplateId",
                schema: "nursing",
                table: "Pathways",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffHealth_StaffId",
                schema: "nursing",
                table: "StaffHealth",
                column: "StaffId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffItems_StaffId",
                schema: "nursing",
                table: "StaffItems",
                column: "StaffId");

            migrationBuilder.CreateIndex(
                name: "IX_StaffItems_TypeId",
                schema: "nursing",
                table: "StaffItems",
                column: "TypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Steps_TemplateId",
                schema: "nursing",
                table: "Steps",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_Templates_Name_Version",
                schema: "nursing",
                table: "Templates",
                columns: new[] { "Name", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Diets",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "Discharges",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "Entries",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "Handover",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "Loans",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "Settings",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "StaffHealth",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "StaffItems",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "Steps",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "Pathways",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "LoanItems",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "ItemTypes",
                schema: "nursing");

            migrationBuilder.DropTable(
                name: "Templates",
                schema: "nursing");
        }
    }
}
