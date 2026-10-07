using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkDollModelTokenV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // V07: chép liên kết cũ characters.product_id sang products.model_id TRƯỚC khi bỏ cột.
            migrationBuilder.Sql(@"
UPDATE products p SET model_id = c.id
FROM characters c
WHERE c.product_id = p.id AND p.model_id IS NULL AND c.is_deleted = false
  AND NOT EXISTS (SELECT 1 FROM products p2 WHERE p2.model_id = c.id);");

            migrationBuilder.DropForeignKey(
                name: "FK_characters_products_product_id",
                table: "characters");

            migrationBuilder.DropIndex(
                name: "IX_characters_product_id",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "product_id",
                table: "characters");

            migrationBuilder.AddColumn<string>(
                name: "batch_label",
                table: "doll_tokens",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_staff_id",
                table: "doll_tokens",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "revoke_reason",
                table: "doll_tokens",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "revoked_at",
                table: "doll_tokens",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "model_key",
                table: "characters",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "model_position_y",
                table: "characters",
                type: "double precision",
                nullable: false,
                defaultValue: -1.2);

            migrationBuilder.AddColumn<double>(
                name: "model_scale",
                table: "characters",
                type: "double precision",
                nullable: false,
                defaultValue: 2.0);

            migrationBuilder.AddColumn<long>(
                name: "model_size_bytes",
                table: "characters",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "model_uploaded_at",
                table: "characters",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "characters",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.CreateIndex(
                name: "idx_doll_tokens_batch_label",
                table: "doll_tokens",
                columns: new[] { "doll_id", "batch_label" });

            // V07: mã cũ bị "thu hồi" kiểu cũ (is_used mà không có chủ) ⇒ trạng thái Revoked.
            migrationBuilder.Sql(@"
UPDATE doll_tokens SET revoked_at = COALESCE(used_at, now()), revoke_reason = 'legacy'
WHERE is_used = true AND user_id IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "idx_doll_tokens_batch_label",
                table: "doll_tokens");

            migrationBuilder.DropColumn(
                name: "batch_label",
                table: "doll_tokens");

            migrationBuilder.DropColumn(
                name: "created_by_staff_id",
                table: "doll_tokens");

            migrationBuilder.DropColumn(
                name: "revoke_reason",
                table: "doll_tokens");

            migrationBuilder.DropColumn(
                name: "revoked_at",
                table: "doll_tokens");

            migrationBuilder.DropColumn(
                name: "model_key",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "model_position_y",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "model_scale",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "model_size_bytes",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "model_uploaded_at",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "characters");

            migrationBuilder.AddColumn<Guid>(
                name: "product_id",
                table: "characters",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_characters_product_id",
                table: "characters",
                column: "product_id");

            migrationBuilder.AddForeignKey(
                name: "FK_characters_products_product_id",
                table: "characters",
                column: "product_id",
                principalTable: "products",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
