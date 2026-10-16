using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class HashAccountTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // V4-26 (L6): DB chỉ giữ SHA-256 hex của token trong link email. Băm luôn token cũ đang chờ (32 ký tự)
            // ⇒ link đã gửi trước khi deploy vẫn dùng được. `<> 64` tránh băm 2 lần nếu chạy lại.
            migrationBuilder.Sql("""
                UPDATE passport_accounts SET email_verification_token = encode(sha256(convert_to(email_verification_token, 'UTF8')), 'hex')
                WHERE email_verification_token IS NOT NULL AND length(email_verification_token) <> 64;
                UPDATE passport_accounts SET password_reset_token = encode(sha256(convert_to(password_reset_token, 'UTF8')), 'hex')
                WHERE password_reset_token IS NOT NULL AND length(password_reset_token) <> 64;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không đảo được băm — không làm gì.
        }
    }
}
