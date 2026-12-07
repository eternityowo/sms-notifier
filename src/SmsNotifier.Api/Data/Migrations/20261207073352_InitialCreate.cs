using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SmsNotifier.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreditNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PhoneNr = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                    table.CheckConstraint("CK_Customers_PhoneNr_E164", "[PhoneNr] LIKE '+[1-9]%' AND [PhoneNr] NOT LIKE '+%[^0-9]%' AND LEN([PhoneNr]) BETWEEN 9 AND 16");
                });

            migrationBuilder.CreateTable(
                name: "Templates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Templates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SmsMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    TemplateType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Recipient = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ProviderStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Error = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TraceParent = table.Column<string>(type: "nvarchar(55)", maxLength: 55, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmsMessages", x => x.Id);
                    table.CheckConstraint("CK_SmsMessages_Recipient_E164", "[Recipient] LIKE '+[1-9]%' AND [Recipient] NOT LIKE '+%[^0-9]%' AND LEN([Recipient]) BETWEEN 9 AND 16");
                    table.ForeignKey(
                        name: "FK_SmsMessages_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Customers",
                columns: new[] { "Id", "Amount", "CreditNumber", "DueDate", "Name", "PhoneNr" },
                values: new object[,]
                {
                    { 1, 250.00m, "CR-100001", new DateOnly(2026, 12, 15), "Max Mustermann", "+4915100000001" },
                    { 2, 1234.56m, "CR-100002", new DateOnly(2026, 11, 30), "Erika Musterfrau", "+4915100000002" },
                    { 3, 89.90m, "CR-100003", new DateOnly(2026, 10, 31), "Jörg Schäfer", "+4915100000003" }
                });

            migrationBuilder.InsertData(
                table: "Templates",
                columns: new[] { "Id", "Body", "Type" },
                values: new object[,]
                {
                    { 1, "{CreditNumber}\nDear {Name},\nplease pay back the amount of {Amount} by {DueDate}.\nKind regards,\nCompanyName", "Reminder" },
                    { 2, "{CreditNumber}\nDear {Name},\nwe have not received your payment of {Amount}, due on {DueDate}. Please pay now to avoid further costs.\nKind regards,\nCompanyName", "DunningNotice" },
                    { 3, "{CreditNumber}\nDear {Name},\nthe amount of {Amount}, due on {DueDate}, is still unpaid. We are therefore terminating your loan agreement. You will receive a letter with details.\nKind regards,\nCompanyName", "Termination" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_CreditNumber",
                table: "Customers",
                column: "CreditNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SmsMessages_CustomerId_TemplateType_CreatedAtUtc",
                table: "SmsMessages",
                columns: new[] { "CustomerId", "TemplateType", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Templates_Type",
                table: "Templates",
                column: "Type",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SmsMessages");

            migrationBuilder.DropTable(
                name: "Templates");

            migrationBuilder.DropTable(
                name: "Customers");
        }
    }
}
