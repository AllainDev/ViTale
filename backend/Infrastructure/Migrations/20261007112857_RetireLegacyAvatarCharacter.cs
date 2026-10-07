using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RetireLegacyAvatarCharacter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // V3-05 (E9): ẩn nhân vật seed cũ (/models/avatar.glb, file đã xoá) — chỉ khi không búp bê/checkpoint nào trỏ tới.
            // Soft delete (is_deleted) để đảo ngược được; không xoá cứng dữ liệu.
            migrationBuilder.Sql("""
                UPDATE characters SET is_deleted = true, updated_at = now()
                WHERE id = '11111111-0000-0000-0000-000000000001'
                  AND model_url = '/models/avatar.glb'
                  AND NOT EXISTS (SELECT 1 FROM products p WHERE p.model_id = characters.id)
                  AND NOT EXISTS (SELECT 1 FROM checkpoints k WHERE k."CharacterId" = characters.id);
            """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE characters SET is_deleted = false WHERE id = '11111111-0000-0000-0000-000000000001';");
        }
    }
}
