using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Món của 8 quán danh bạ OSM (Toshi Fusion bỏ "phở": là "phở Nhật") chưa có món / chỉ có "món việt": MiniMax tra menu trên web (trang chính thức,
    /// báo, TripAdvisor, trang giao đồ ăn), script soát đoạn trích nguyên văn + tên quán trong trang + chữ món trong đoạn trích
    /// (mm-out/tools/verify_menu.py). Gộp với món gắn từ tên quán.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261030070000_MenuDishes")]
    public partial class MenuDishes : Migration
    {
        private static readonly (string Ref, string Dishes)[] Rows =
        {
            ("node/721788305", "phở; phở gà; bánh mì; nem; nem cuốn; cà phê"),
            ("node/975757197", "mì; đồ nhật"),
            ("node/997997620", "phở; bún; bún chả"),
            ("node/2495836898", "chả cá; hải sản"),
            ("node/4486692390", "mì; vịt"),
            ("node/3684899299", "bún; bún đậu; lẩu; nướng"),
            ("node/4740929425", "lẩu; cháo; cơm; chè"),
            ("node/5485794302", "nem; nem nướng; lẩu; nướng"),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            static string Q(string s) => "'" + s.Replace("'", "''") + "'";
            foreach (var (sourceRef, dishes) in Rows)
                migrationBuilder.Sql($"UPDATE food_places SET dishes = {Q(dishes)} WHERE source_ref = {Q(sourceRef)};");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không khôi phục món cũ (gắn từ tên quán): chạy lại OsmFoodPlaces* nếu cần.
        }
    }
}
