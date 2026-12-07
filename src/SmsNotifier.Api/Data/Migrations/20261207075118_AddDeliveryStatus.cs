using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmsNotifier.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ProviderStatusAtUtc",
                table: "SmsMessages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProviderStatusReason",
                table: "SmsMessages",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProviderStatusAtUtc",
                table: "SmsMessages");

            migrationBuilder.DropColumn(
                name: "ProviderStatusReason",
                table: "SmsMessages");
        }
    }
}
