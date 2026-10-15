using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeAccountEmails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // V4-23: email tài khoản luôn chữ thường, không khoảng trắng ⇒ GetByEmailAsync so `==` dùng được chỉ mục unique.
            // 2 email chỉ khác hoa/thường ⇒ vi phạm unique ⇒ migration lỗi và không đổi gì (transaction) — chủ dự án kiểm trước.
            migrationBuilder.Sql("UPDATE passport_accounts SET email = lower(trim(email)) WHERE email <> lower(trim(email));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không khôi phục được hoa/thường cũ — không làm gì.
        }
    }
}
