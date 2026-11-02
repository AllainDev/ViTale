using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Món của 20 quán (soát tay: bỏ Tung's Kitchen — nguồn là blog công thức) danh bạ OSM chưa có món / chỉ có "món việt": MiniMax tra menu trên web (trang chính thức,
    /// báo, TripAdvisor, trang giao đồ ăn), script soát đoạn trích nguyên văn + tên quán trong trang + chữ món trong đoạn trích
    /// (mm-out/tools/verify_menu.py). Gộp với món gắn từ tên quán.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261030080000_MenuDishes2")]
    public partial class MenuDishes2 : Migration
    {
        private static readonly (string Ref, string Dishes)[] Rows =
        {
            ("node/3684980414", "bún; bún đậu; bánh cuốn; nem; nem rán; nướng"),
            ("node/12628841472", "lẩu; nướng; hải sản"),
            ("node/13907404801", "bún; nem; nem rán; chả cá"),
            ("node/4749010039", "phở; bún; mì; cơm"),
            ("node/7644944385", "nem; nem chua; nem cuốn"),
            ("node/12404466212", "cơm"),
            ("node/4741566930", "cà phê; kem; bánh ngọt; burger; món âu"),
            ("node/4750266796", "lẩu; ốc; nướng"),
            ("node/4790082725", "nướng; pizza; burger"),
            ("node/4976315121", "lẩu; nướng; cơm; chay"),
            ("node/5242789221", "chả cá; lẩu; nướng; hải sản"),
            ("node/5485710758", "bánh xèo; nem; nem nướng; lẩu; cháo; nướng; cơm"),
            ("node/5485760264", "bún; bún bò; bánh xèo; nem; nem nướng; cháo; nướng; cơm; chè"),
            ("node/5485768199", "bún; bún bò; nem; nem nướng; lẩu; cháo; nướng; cơm; chè"),
            ("node/5485771446", "nem; nem nướng; nướng"),
            ("node/5485779646", "miến; nướng; đồ hàn"),
            ("node/5485788108", "lẩu; ốc; nướng; hải sản"),
            // bỏ: "node/4759687343" (Tung's Kitchen, nguồn blog)
            ("node/5842314385", "miến; bánh đa cua"), // soát tay: "miếng chả cá" là đồ ăn kèm, không phải món chả cá
            ("node/6035928576", "nem; chả cá; xôi; lẩu; cháo; nướng; hải sản"),
            ("node/6603275733", "lẩu; nướng"),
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
