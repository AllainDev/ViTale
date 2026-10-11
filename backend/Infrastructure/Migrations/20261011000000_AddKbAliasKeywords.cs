using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// V-041: thêm tên gọi dân gian vào keywords của KB. Người dùng hỏi "Hồ Gươm", "Lăng Bác"
    /// nhưng row chỉ ghi "Hồ Hoàn Kiếm", "Lăng Chủ tịch Hồ Chí Minh" ⇒ search trượt và LLM bịa.
    /// Chỉ là UPDATE dữ liệu (KB nạp bằng tools/GenerateHanoiKb), không đổi schema nên
    /// không có BuildTargetModel. Idempotent: bỏ qua row đã có alias.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261011000000_AddKbAliasKeywords")]
    public partial class AddKbAliasKeywords : Migration
    {
        private static readonly (string Language, string Topic, string Alias)[] Aliases =
        {
            ("vi", "Hoan Kiem Lake", "Hồ Gươm"),
            ("vi", "Turtle Tower Hoan Kiem Lake", "Hồ Gươm"),
            ("vi", "Ho Chi Minh Mausoleum", "Lăng Bác, Lăng Chủ tịch Hồ Chí Minh"),
            ("en", "Hoan Kiem Lake", "Ho Guom, Sword Lake"),
            ("en", "Turtle Tower Hoan Kiem Lake", "Ho Guom, Sword Lake"),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (language, topic, alias) in Aliases)
                migrationBuilder.Sql($"""
                    UPDATE hanoi_knowledge SET keywords = concat_ws(', ', nullif(keywords, ''), '{alias}')
                    WHERE language = '{language}' AND topic = '{topic}'
                      AND coalesce(keywords, '') NOT LIKE '%{alias}%';
                    """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var (language, topic, alias) in Aliases)
                migrationBuilder.Sql($"""
                    UPDATE hanoi_knowledge SET keywords = replace(keywords, ', {alias}', '')
                    WHERE language = '{language}' AND topic = '{topic}';
                    """);
        }
    }
}
