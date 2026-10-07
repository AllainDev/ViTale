using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class QrImportPreviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // V3-01: migration V27 (SQL viết tay) quên cột archived_at mà model có ⇒ mọi INSERT lô bị lỗi 42703.
            migrationBuilder.Sql("ALTER TABLE doll_token_batches ADD COLUMN IF NOT EXISTS archived_at timestamp with time zone NULL;");

            migrationBuilder.CreateTable(
                name: "qr_import_previews",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    committed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_qr_import_previews", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "idx_qr_import_previews_expires_at",
                table: "qr_import_previews",
                column: "expires_at");

            // FK đã được migration V27 tạo trong CREATE TABLE — chỉ thêm nếu DB nào đó thiếu.
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'fk_doll_token_events_token') THEN
                        ALTER TABLE doll_token_events ADD CONSTRAINT fk_doll_token_events_token
                            FOREIGN KEY (token_id) REFERENCES doll_tokens(id) ON DELETE CASCADE;
                    END IF;
                END $$;
            """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "qr_import_previews");
        }
    }
}
