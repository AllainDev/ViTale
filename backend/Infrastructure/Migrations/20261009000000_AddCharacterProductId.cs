using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// V-XXX fix-admin-baseline (bổ sung): thêm cột product_id (nullable UUID) vào bảng characters
    /// làm FK ngược của Product.ModelId. Cho phép query `Character.Query().Where(c => c.ProductId == p.Id)`
    /// ở AdminController.GetDolls và các query khác (DollOwnershipService.GetMineAsync JOIN products+characters).
    ///
    /// Migration này đã được áp dụng thủ công lên dev DB 2026-10-09 (ALTER TABLE + CREATE INDEX) trước
    /// khi tạo file, để không chặn V-32 verify end-to-end. Tạo file migration để schema đồng bộ
    /// cho fresh DB + future deploys.
    /// </summary>
    public partial class AddCharacterProductId : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Cột nullable vì nhân vật global (không gắn Doll) vẫn hợp lệ.
            migrationBuilder.AddColumn<Guid>(
                name: "product_id",
                table: "characters",
                type: "uuid",
                nullable: true);

            // FK + index tương tự pattern của các mối quan hệ Character↔Product khác.
            // ON DELETE SET NULL: nếu Doll bị xoá, Character vẫn còn (global) — chỉ mất liên kết.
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

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_characters_products_product_id",
                table: "characters");
            migrationBuilder.DropIndex(
                name: "IX_characters_product_id",
                table: "characters");
            migrationBuilder.DropColumn(
                name: "product_id",
                table: "characters");
        }
    }
}
