using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkProductModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "model_id",
                table: "products",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "idx_products_model_id",
                table: "products",
                column: "model_id",
                unique: true,
                filter: "model_id IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_products_characters_model_id",
                table: "products",
                column: "model_id",
                principalTable: "characters",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_products_characters_model_id",
                table: "products");

            migrationBuilder.DropIndex(
                name: "idx_products_model_id",
                table: "products");

            migrationBuilder.DropColumn(
                name: "model_id",
                table: "products");
        }
    }
}
