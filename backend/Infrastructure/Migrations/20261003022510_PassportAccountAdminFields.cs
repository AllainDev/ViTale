using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PassportAccountAdminFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "anonymized_at",
                table: "passport_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "deleted_at",
                table: "passport_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lock_reason",
                table: "passport_accounts",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "locked_at",
                table: "passport_accounts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "idx_passport_accounts_deleted_at",
                table: "passport_accounts",
                column: "deleted_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_passport_accounts_deleted_at",
                table: "passport_accounts");

            migrationBuilder.DropColumn(
                name: "anonymized_at",
                table: "passport_accounts");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "passport_accounts");

            migrationBuilder.DropColumn(
                name: "lock_reason",
                table: "passport_accounts");

            migrationBuilder.DropColumn(
                name: "locked_at",
                table: "passport_accounts");
        }
    }
}
