using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrightPas.Accounting.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class Operations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                schema: "accounting",
                table: "Lines",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PurchaseOrderId",
                schema: "accounting",
                table: "Documents",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnReason",
                schema: "accounting",
                table: "Documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SubmittedBy",
                schema: "accounting",
                table: "Documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SubmittedUtc",
                schema: "accounting",
                table: "Documents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                schema: "accounting",
                table: "DocumentLines",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OrderLineId",
                schema: "accounting",
                table: "DocumentLines",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BankChangedUtc",
                schema: "accounting",
                table: "Contacts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BankNumber",
                schema: "accounting",
                table: "Contacts",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NoReminders",
                schema: "accounting",
                table: "Contacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "BillApproval",
                schema: "accounting",
                table: "Companies",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "BillApprovalOver",
                schema: "accounting",
                table: "Companies",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "BankNumber",
                schema: "accounting",
                table: "Accounts",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Assets",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Number = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Serial = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    PurchaseDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Cost = table.Column<long>(type: "bigint", nullable: false),
                    Residual = table.Column<long>(type: "bigint", nullable: false),
                    Method = table.Column<int>(type: "int", nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostAccountId = table.Column<int>(type: "int", nullable: false),
                    AccumulatedAccountId = table.Column<int>(type: "int", nullable: false),
                    ExpenseAccountId = table.Column<int>(type: "int", nullable: false),
                    OpeningDepreciation = table.Column<long>(type: "bigint", nullable: false),
                    DepreciatedTo = table.Column<DateOnly>(type: "date", nullable: true),
                    DisposedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    DisposalEntryId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assets_Accounts_AccumulatedAccountId",
                        column: x => x.AccumulatedAccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assets_Accounts_CostAccountId",
                        column: x => x.CostAccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assets_Accounts_ExpenseAccountId",
                        column: x => x.ExpenseAccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assets_Entries_DisposalEntryId",
                        column: x => x.DisposalEntryId,
                        principalSchema: "accounting",
                        principalTable: "Entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Budgets",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Budgets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Budgets_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Departments",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Archived = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Departments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FeedSettings",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    On = table.Column<bool>(type: "bit", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IncomeAccountId = table.Column<int>(type: "int", nullable: false),
                    BankAccountId = table.Column<int>(type: "int", nullable: false),
                    TakingsAccountId = table.Column<int>(type: "int", nullable: false),
                    LastRunUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedSettings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedSettings_Accounts_BankAccountId",
                        column: x => x.BankAccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeedSettings_Accounts_IncomeAccountId",
                        column: x => x.IncomeAccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeedSettings_Accounts_TakingsAccountId",
                        column: x => x.TakingsAccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Orders",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ContactId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpectedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DeliverTo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AmountsIncludeGst = table.Column<bool>(type: "bit", nullable: false),
                    Total = table.Column<long>(type: "bigint", nullable: false),
                    Gst = table.Column<long>(type: "bigint", nullable: false),
                    SubmittedBy = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReturnReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EmailedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EmailedTo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Orders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Orders_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "accounting",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentRuns",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    BankAccountId = table.Column<int>(type: "int", nullable: false),
                    BankNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Format = table.Column<int>(type: "int", nullable: false),
                    Total = table.Column<long>(type: "bigint", nullable: false),
                    JournalEntryId = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentRuns_Accounts_BankAccountId",
                        column: x => x.BankAccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentRuns_Entries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "accounting",
                        principalTable: "Entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReminderSettings",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Automatic = table.Column<bool>(type: "bit", nullable: false),
                    FirstDays = table.Column<int>(type: "int", nullable: false),
                    SecondDays = table.Column<int>(type: "int", nullable: false),
                    FinalDays = table.Column<int>(type: "int", nullable: false),
                    Minimum = table.Column<long>(type: "bigint", nullable: false),
                    LastRunUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Problem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReminderSettings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RemindersSent",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    Stage = table.Column<int>(type: "int", nullable: false),
                    SentUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    To = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RemindersSent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RemindersSent_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalSchema: "accounting",
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Repeating",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<int>(type: "int", nullable: false),
                    ContactId = table.Column<int>(type: "int", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AmountsIncludeGst = table.Column<bool>(type: "bit", nullable: false),
                    Frequency = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    NextDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DueRule = table.Column<int>(type: "int", nullable: false),
                    DueDays = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    Paused = table.Column<bool>(type: "bit", nullable: false),
                    ChangedBy = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Problem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Repeating", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Repeating_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "accounting",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SourceLinks",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    SourceId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Number = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DocumentId = table.Column<int>(type: "int", nullable: true),
                    JournalEntryId = table.Column<int>(type: "int", nullable: true),
                    WasThere = table.Column<bool>(type: "bit", nullable: false),
                    Undone = table.Column<bool>(type: "bit", nullable: false),
                    Problem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SourceLinks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Depreciation",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FixedAssetId = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false),
                    Before = table.Column<DateOnly>(type: "date", nullable: true),
                    JournalEntryId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Depreciation", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Depreciation_Assets_FixedAssetId",
                        column: x => x.FixedAssetId,
                        principalSchema: "accounting",
                        principalTable: "Assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Depreciation_Entries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "accounting",
                        principalTable: "Entries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrderLines",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PurchaseOrderId = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    Tax = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderLines_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderLines_Orders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalSchema: "accounting",
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PaymentRunItems",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentRunId = table.Column<int>(type: "int", nullable: false),
                    DocumentId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BankNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentRunItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentRunItems_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalSchema: "accounting",
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentRunItems_PaymentRuns_PaymentRunId",
                        column: x => x.PaymentRunId,
                        principalSchema: "accounting",
                        principalTable: "PaymentRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RepeatingLines",
                schema: "accounting",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RepeatingDocumentId = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AccountId = table.Column<int>(type: "int", nullable: false),
                    Tax = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepeatingLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RepeatingLines_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "accounting",
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RepeatingLines_Repeating_RepeatingDocumentId",
                        column: x => x.RepeatingDocumentId,
                        principalSchema: "accounting",
                        principalTable: "Repeating",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assets_AccumulatedAccountId",
                schema: "accounting",
                table: "Assets",
                column: "AccumulatedAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_CostAccountId",
                schema: "accounting",
                table: "Assets",
                column: "CostAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_DisposalEntryId",
                schema: "accounting",
                table: "Assets",
                column: "DisposalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_ExpenseAccountId",
                schema: "accounting",
                table: "Assets",
                column: "ExpenseAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Budgets_AccountId_Month",
                schema: "accounting",
                table: "Budgets",
                columns: new[] { "AccountId", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Departments_Name",
                schema: "accounting",
                table: "Departments",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Depreciation_FixedAssetId_Month",
                schema: "accounting",
                table: "Depreciation",
                columns: new[] { "FixedAssetId", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Depreciation_JournalEntryId",
                schema: "accounting",
                table: "Depreciation",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedSettings_BankAccountId",
                schema: "accounting",
                table: "FeedSettings",
                column: "BankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedSettings_IncomeAccountId",
                schema: "accounting",
                table: "FeedSettings",
                column: "IncomeAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedSettings_TakingsAccountId",
                schema: "accounting",
                table: "FeedSettings",
                column: "TakingsAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderLines_AccountId",
                schema: "accounting",
                table: "OrderLines",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderLines_PurchaseOrderId",
                schema: "accounting",
                table: "OrderLines",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ContactId",
                schema: "accounting",
                table: "Orders",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Number",
                schema: "accounting",
                table: "Orders",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRunItems_DocumentId",
                schema: "accounting",
                table: "PaymentRunItems",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRunItems_PaymentRunId",
                schema: "accounting",
                table: "PaymentRunItems",
                column: "PaymentRunId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRuns_BankAccountId",
                schema: "accounting",
                table: "PaymentRuns",
                column: "BankAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentRuns_JournalEntryId",
                schema: "accounting",
                table: "PaymentRuns",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_RemindersSent_DocumentId_Stage",
                schema: "accounting",
                table: "RemindersSent",
                columns: new[] { "DocumentId", "Stage" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Repeating_ContactId",
                schema: "accounting",
                table: "Repeating",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_RepeatingLines_AccountId",
                schema: "accounting",
                table: "RepeatingLines",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RepeatingLines_RepeatingDocumentId",
                schema: "accounting",
                table: "RepeatingLines",
                column: "RepeatingDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SourceLinks_Kind_SourceId",
                schema: "accounting",
                table: "SourceLinks",
                columns: new[] { "Kind", "SourceId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Budgets",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Departments",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Depreciation",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "FeedSettings",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "OrderLines",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "PaymentRunItems",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "ReminderSettings",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "RemindersSent",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "RepeatingLines",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "SourceLinks",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Assets",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Orders",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "PaymentRuns",
                schema: "accounting");

            migrationBuilder.DropTable(
                name: "Repeating",
                schema: "accounting");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                schema: "accounting",
                table: "Lines");

            migrationBuilder.DropColumn(
                name: "PurchaseOrderId",
                schema: "accounting",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "ReturnReason",
                schema: "accounting",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SubmittedBy",
                schema: "accounting",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SubmittedUtc",
                schema: "accounting",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                schema: "accounting",
                table: "DocumentLines");

            migrationBuilder.DropColumn(
                name: "OrderLineId",
                schema: "accounting",
                table: "DocumentLines");

            migrationBuilder.DropColumn(
                name: "BankChangedUtc",
                schema: "accounting",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "BankNumber",
                schema: "accounting",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "NoReminders",
                schema: "accounting",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "BillApproval",
                schema: "accounting",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "BillApprovalOver",
                schema: "accounting",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "BankNumber",
                schema: "accounting",
                table: "Accounts");
        }
    }
}
