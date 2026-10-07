using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CheckpointDestinationContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_published",
                table: "checkpoints",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "place_type",
                table: "checkpoints",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "spot");

            migrationBuilder.AddColumn<int>(
                name: "sort_order",
                table: "checkpoints",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "sources",
                table: "checkpoints",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "story_en",
                table: "checkpoints",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "story_vi",
                table: "checkpoints",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "summary_en",
                table: "checkpoints",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "summary_vi",
                table: "checkpoints",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "checkpoint_images",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    checkpoint_id = table.Column<Guid>(type: "uuid", nullable: false),
                    r2_key = table.Column<string>(type: "text", nullable: false),
                    thumb_r2_key = table.Column<string>(type: "text", nullable: true),
                    width = table.Column<int>(type: "integer", nullable: false),
                    height = table.Column<int>(type: "integer", nullable: false),
                    alt_en = table.Column<string>(type: "text", nullable: true),
                    alt_vi = table.Column<string>(type: "text", nullable: true),
                    credit = table.Column<string>(type: "text", nullable: false),
                    license = table.Column<string>(type: "text", nullable: false),
                    source_url = table.Column<string>(type: "text", nullable: true),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_checkpoint_images", x => x.id);
                    table.ForeignKey(
                        name: "FK_checkpoint_images_checkpoints_checkpoint_id",
                        column: x => x.checkpoint_id,
                        principalTable: "checkpoints",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_checkpoint_images_cp",
                table: "checkpoint_images",
                column: "checkpoint_id");

            // V3-10: chuẩn hoá dữ liệu cũ rồi khoá bằng CHECK. Toạ độ dùng NOT VALID
            // để không chặn migration nếu prod có dòng lệch; dòng mới vẫn bị kiểm.
            migrationBuilder.Sql("""
                UPDATE checkpoints SET radius = 50 WHERE radius < 50;
                UPDATE checkpoints SET radius = 5000 WHERE radius > 5000;
                UPDATE checkpoints SET place_type = 'spot' WHERE place_type IS NULL OR place_type = '';
                ALTER TABLE checkpoints DROP CONSTRAINT IF EXISTS ck_checkpoints_radius;
                ALTER TABLE checkpoints ADD CONSTRAINT ck_checkpoints_radius CHECK (radius BETWEEN 50 AND 5000);
                ALTER TABLE checkpoints DROP CONSTRAINT IF EXISTS ck_checkpoints_place_type;
                ALTER TABLE checkpoints ADD CONSTRAINT ck_checkpoints_place_type CHECK (place_type IN ('spot','complex','town','vast'));
                ALTER TABLE checkpoints DROP CONSTRAINT IF EXISTS ck_checkpoints_lat;
                ALTER TABLE checkpoints ADD CONSTRAINT ck_checkpoints_lat CHECK (latitude BETWEEN 8 AND 24) NOT VALID;
                ALTER TABLE checkpoints DROP CONSTRAINT IF EXISTS ck_checkpoints_lng;
                ALTER TABLE checkpoints ADD CONSTRAINT ck_checkpoints_lng CHECK (longitude BETWEEN 102 AND 118) NOT VALID;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE checkpoints DROP CONSTRAINT IF EXISTS ck_checkpoints_radius;
                ALTER TABLE checkpoints DROP CONSTRAINT IF EXISTS ck_checkpoints_place_type;
                ALTER TABLE checkpoints DROP CONSTRAINT IF EXISTS ck_checkpoints_lat;
                ALTER TABLE checkpoints DROP CONSTRAINT IF EXISTS ck_checkpoints_lng;
                """);

            migrationBuilder.DropTable(
                name: "checkpoint_images");

            migrationBuilder.DropColumn(
                name: "is_published",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "place_type",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "sort_order",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "sources",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "story_en",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "story_vi",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "summary_en",
                table: "checkpoints");

            migrationBuilder.DropColumn(
                name: "summary_vi",
                table: "checkpoints");
        }
    }
}
