using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Món của 20 quán danh bạ OSM chưa có món / chỉ có "món việt": MiniMax tra menu trên web (trang chính thức,
    /// báo, TripAdvisor, trang giao đồ ăn), script soát đoạn trích nguyên văn + tên quán trong trang + chữ món trong đoạn trích
    /// (mm-out/tools/verify_menu.py). Gộp với món gắn từ tên quán.
    /// Giờ mở cửa của 18 quán (câu giờ nguyên văn trong trang, script đổi sang dạng OSM; chỉ điền quán chưa có giờ).
    /// Tắt 4 quán trang ghi đã đóng cửa hẳn.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261101000000_MenuDishes3")]
    public partial class MenuDishes3 : Migration
    {
        private static readonly (string Ref, string Dishes)[] Rows =
        {
            ("node/2256217991", "trà; bánh ngọt; món âu"),
            ("node/3769973034", "lẩu; cơm"),
            ("node/4176320992", "bia"),
            ("node/4193558991", "cà phê; cà phê trứng; bia; món âu"),
            ("node/4437567193", "nướng; cà phê; trà; trà sữa"),
            ("node/4486827794", "lẩu; nướng"),
            ("node/4576672189", "bún; bún chả; nướng"),
            ("node/4611124990", "chay"),
            ("node/5485796749", "mì; nướng; cơm; món âu"),
            ("node/5485802345", "nướng; cơm"),
            ("node/5826775185", "phở; nướng; vịt; hải sản; kem"),
            ("node/6176851685", "bánh xèo; lẩu; ốc; nướng"),
            ("node/6385048425", "mì; món hoa"),
            ("node/6525781986", "phở; phở cuốn; ốc; nướng; cơm; vịt; hải sản; chè; bar"),
            ("node/6658017286", "cà phê; trà; trà sữa"),
            ("node/6689625508", "nem; nem chua; nem cuốn"),
            ("node/6924038649", "mì; lẩu; cơm; đồ nhật"),
            ("node/6924855571", "phở; phở bò; bún; bún chả; bún riêu; bún thang; nem; nem rán; nem cuốn; chả cá; hải sản"),
            ("node/7055985628", "lẩu; nướng; hải sản"),
            ("node/9931536195", "bánh mì"),
        };

        private static readonly (string Ref, string Hours)[] HoursRows =
        {
            ("node/3769973034", "Mo-Su 09:00-23:30"),
            ("node/4176320992", "Mo-Su 09:00-23:00"),
            ("node/4193558991", "Mo-Su 07:30-23:00"),
            ("node/4437567193", "Mo-Su 10:00-21:00"),
            ("node/4550335291", "Mo-Su 10:00-23:00"),
            ("node/4611124990", "Mo-Su 07:00-21:00"),
            ("node/5485796749", "Mo-Su 08:30-22:30"),
            ("node/5485802345", "Mo-Su 09:00-21:00"),
            ("node/6176851685", "Mo-Su 10:00-14:00,17:00-22:00"),
            ("node/6520665188", "Mo-Su 08:30-19:30"),
            ("node/6525781986", "Mo-Su 10:00-22:00"),
            ("node/6689625508", "Mo-Su 10:00-21:00"),
            ("node/6924038649", "Mo-Su 10:00-20:00"),
            ("node/6924855571", "Mo-Su 09:00-23:00"),
            ("node/7055897253", "Mo-Su 08:00-22:00"),
            ("node/7055985628", "Mo-Su 08:00-22:30"),
            ("node/8354007215", "Mo-Su 09:00-22:00"),
            ("node/9931536195", "Mo-Su 06:10-23:30"),
        };

        private static readonly string[] ClosedRefs =
        {
            "node/3684980414", // Quán Thị Mẹt
            "node/998227583", // Nhà Hàng Green Mango
            "node/3496893646", // Quan An Ngon
            "node/4286225207", // OiShi Ngon
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            static string Q(string s) => "'" + s.Replace("'", "''") + "'";
            foreach (var (sourceRef, dishes) in Rows)
                migrationBuilder.Sql($"UPDATE food_places SET dishes = {Q(dishes)} WHERE source_ref = {Q(sourceRef)};");
            foreach (var (sourceRef, hours) in HoursRows)
                migrationBuilder.Sql($"UPDATE food_places SET opening_hours = {Q(hours)} WHERE source_ref = {Q(sourceRef)} AND opening_hours IS NULL;");
            foreach (var sourceRef in ClosedRefs)
                migrationBuilder.Sql($"UPDATE food_places SET is_active = false WHERE source_ref = {Q(sourceRef)};");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không khôi phục món cũ (gắn từ tên quán): chạy lại OsmFoodPlaces* nếu cần.
            static string Q(string s) => "'" + s.Replace("'", "''") + "'";
            foreach (var sourceRef in ClosedRefs)
                migrationBuilder.Sql($"UPDATE food_places SET is_active = true WHERE source_ref = {Q(sourceRef)};");
        }
    }
}
