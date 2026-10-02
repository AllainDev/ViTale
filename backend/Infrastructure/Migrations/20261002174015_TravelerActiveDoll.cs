using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TravelerActiveDoll : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "active_doll_id",
                table: "travelers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_travelers_active_doll_id",
                table: "travelers",
                column: "active_doll_id");

            migrationBuilder.AddForeignKey(
                name: "FK_travelers_products_active_doll_id",
                table: "travelers",
                column: "active_doll_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_travelers_products_active_doll_id",
                table: "travelers");

            migrationBuilder.DropIndex(
                name: "IX_travelers_active_doll_id",
                table: "travelers");

            migrationBuilder.DropColumn(
                name: "active_doll_id",
                table: "travelers");
        }
    }
}
