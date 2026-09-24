using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class GamificationChildrenReferenceTravelerId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_user_badges_user_gamification_profiles_user_id",
                table: "user_badges");

            migrationBuilder.DropForeignKey(
                name: "FK_user_stamps_user_gamification_profiles_user_id",
                table: "user_stamps");

            migrationBuilder.DropForeignKey(
                name: "FK_xp_transactions_user_gamification_profiles_user_id",
                table: "xp_transactions");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_user_gamification_profiles_user_id",
                table: "user_gamification_profiles",
                column: "user_id");

            // F-026: đổi dữ liệu cũ user_id = profile.id  →  user_id = traveler id
            // (profile.user_id). Ánh xạ 1-1 nên không đụng unique index; dòng nào
            // không khớp profile sẽ làm AddForeignKey bên dưới thất bại và cả
            // migration rollback — không có dữ liệu bị ghi dở.
            migrationBuilder.Sql("UPDATE user_stamps c SET user_id = p.user_id FROM user_gamification_profiles p WHERE c.user_id = p.id;");
            migrationBuilder.Sql("UPDATE user_badges c SET user_id = p.user_id FROM user_gamification_profiles p WHERE c.user_id = p.id;");
            migrationBuilder.Sql("UPDATE xp_transactions c SET user_id = p.user_id FROM user_gamification_profiles p WHERE c.user_id = p.id;");

            migrationBuilder.AddForeignKey(
                name: "FK_user_badges_user_gamification_profiles_user_id",
                table: "user_badges",
                column: "user_id",
                principalTable: "user_gamification_profiles",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_stamps_user_gamification_profiles_user_id",
                table: "user_stamps",
                column: "user_id",
                principalTable: "user_gamification_profiles",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_xp_transactions_user_gamification_profiles_user_id",
                table: "xp_transactions",
                column: "user_id",
                principalTable: "user_gamification_profiles",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_user_badges_user_gamification_profiles_user_id",
                table: "user_badges");

            migrationBuilder.DropForeignKey(
                name: "FK_user_stamps_user_gamification_profiles_user_id",
                table: "user_stamps");

            migrationBuilder.DropForeignKey(
                name: "FK_xp_transactions_user_gamification_profiles_user_id",
                table: "xp_transactions");

            // F-026: đổi dữ liệu cũ user_id = profile.id  →  user_id = traveler id
            // (profile.user_id). Ánh xạ 1-1 nên không đụng unique index; dòng nào
            // không khớp profile sẽ làm AddForeignKey bên dưới thất bại và cả
            // F-026 (Down): đưa user_id từ traveler id về lại profile.id.
            migrationBuilder.Sql("UPDATE user_stamps c SET user_id = p.id FROM user_gamification_profiles p WHERE c.user_id = p.user_id;");
            migrationBuilder.Sql("UPDATE user_badges c SET user_id = p.id FROM user_gamification_profiles p WHERE c.user_id = p.user_id;");
            migrationBuilder.Sql("UPDATE xp_transactions c SET user_id = p.id FROM user_gamification_profiles p WHERE c.user_id = p.user_id;");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_user_gamification_profiles_user_id",
                table: "user_gamification_profiles");

            migrationBuilder.AddForeignKey(
                name: "FK_user_badges_user_gamification_profiles_user_id",
                table: "user_badges",
                column: "user_id",
                principalTable: "user_gamification_profiles",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_stamps_user_gamification_profiles_user_id",
                table: "user_stamps",
                column: "user_id",
                principalTable: "user_gamification_profiles",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_xp_transactions_user_gamification_profiles_user_id",
                table: "xp_transactions",
                column: "user_id",
                principalTable: "user_gamification_profiles",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
