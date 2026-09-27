using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDollDetailFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "accessories",
                table: "products",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "care_en",
                table: "products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "care_vi",
                table: "products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description_vi",
                table: "products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "height_cm",
                table: "products",
                type: "numeric(5,1)",
                precision: 5,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "material_vi",
                table: "products",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "name_vi",
                table: "products",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "outfit_en",
                table: "products",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "outfit_vi",
                table: "products",
                type: "jsonb",
                nullable: false,
                defaultValueSql: "'[]'::jsonb");

            migrationBuilder.AddColumn<string>(
                name: "slug",
                table: "products",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "stamp_text",
                table: "products",
                type: "character varying(24)",
                maxLength: 24,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "story_en",
                table: "products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "story_vi",
                table: "products",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "subtitle_en",
                table: "products",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "subtitle_vi",
                table: "products",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "weight_grams",
                table: "products",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "product_images",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    url = table.Column<string>(type: "text", nullable: false),
                    alt_en = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    alt_vi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    caption_en = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    caption_vi = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_images", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_images_products_product_id",
                        column: x => x.product_id,
                        principalTable: "products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_products_slug",
                table: "products",
                column: "slug",
                unique: true,
                filter: "slug IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "idx_product_images_product_sort",
                table: "product_images",
                columns: new[] { "product_id", "sort_order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "product_images");

            migrationBuilder.DropIndex(
                name: "idx_products_slug",
                table: "products");

            migrationBuilder.DropColumn(
                name: "accessories",
                table: "products");

            migrationBuilder.DropColumn(
                name: "care_en",
                table: "products");

            migrationBuilder.DropColumn(
                name: "care_vi",
                table: "products");

            migrationBuilder.DropColumn(
                name: "description_vi",
                table: "products");

            migrationBuilder.DropColumn(
                name: "height_cm",
                table: "products");

            migrationBuilder.DropColumn(
                name: "material_vi",
                table: "products");

            migrationBuilder.DropColumn(
                name: "name_vi",
                table: "products");

            migrationBuilder.DropColumn(
                name: "outfit_en",
                table: "products");

            migrationBuilder.DropColumn(
                name: "outfit_vi",
                table: "products");

            migrationBuilder.DropColumn(
                name: "slug",
                table: "products");

            migrationBuilder.DropColumn(
                name: "stamp_text",
                table: "products");

            migrationBuilder.DropColumn(
                name: "story_en",
                table: "products");

            migrationBuilder.DropColumn(
                name: "story_vi",
                table: "products");

            migrationBuilder.DropColumn(
                name: "subtitle_en",
                table: "products");

            migrationBuilder.DropColumn(
                name: "subtitle_vi",
                table: "products");

            migrationBuilder.DropColumn(
                name: "weight_grams",
                table: "products");
        }
    }
}
