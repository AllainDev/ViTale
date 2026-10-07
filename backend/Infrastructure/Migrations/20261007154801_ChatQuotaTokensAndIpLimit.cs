using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// Hợp nhất freemium (Dương) + V3-08. Bảng chat_quota_usage và premium_subscriptions đã được tạo ở
    /// migration 20261007011015_AddChatQuotaAndSubscription (SQL tay) — ở đây chỉ thêm cột tokens_used
    /// (lượt quy ra token) và bảng chat_ip_accounts (giới hạn tài khoản miễn phí / IP).
    /// Phần CreateTable trùng do snapshot cũ chưa có 2 bảng trên đã được bỏ khỏi file sinh tự động.
    /// </remarks>
    public partial class ChatQuotaTokensAndIpLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "tokens_used",
                table: "chat_quota_usage",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "chat_ip_accounts",
                columns: table => new
                {
                    ip_hash = table.Column<string>(type: "text", nullable: false),
                    traveler_id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chat_ip_accounts", x => new { x.ip_hash, x.traveler_id });
                    table.ForeignKey(
                        name: "FK_chat_ip_accounts_travelers_traveler_id",
                        column: x => x.traveler_id,
                        principalTable: "travelers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_chat_ip_accounts_ip_seen",
                table: "chat_ip_accounts",
                columns: new[] { "ip_hash", "last_seen_at" });

            migrationBuilder.CreateIndex(
                name: "IX_chat_ip_accounts_traveler_id",
                table: "chat_ip_accounts",
                column: "traveler_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chat_ip_accounts");

            migrationBuilder.DropColumn(
                name: "tokens_used",
                table: "chat_quota_usage");
        }
    }
}
