using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Món của 24 quán danh bạ OSM chưa có món / chỉ có "món việt": MiniMax tra menu trên web (trang chính thức,
    /// báo, TripAdvisor, trang giao đồ ăn), script soát đoạn trích nguyên văn + tên quán trong trang + chữ món trong đoạn trích
    /// (mm-out/tools/verify_menu.py). Gộp với món gắn từ tên quán.
    /// Giờ mở cửa của 20 quán (câu giờ nguyên văn trong trang, script đổi sang dạng OSM; chỉ điền quán chưa có giờ).
    /// Tắt 0 quán trang ghi đã đóng cửa hẳn.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261101010000_MenuDishes4")]
    public partial class MenuDishes4 : Migration
    {
        private static readonly (string Ref, string Dishes)[] Rows =
        {
            ("node/7123582887", "bún; bún chả; bún bò; mì; cơm; cà phê; trà; burger"),
            ("node/7176669037", "phở; phở gà; bún; nem; hải sản"),
            ("node/7612528482", "nem; nem rán; chả cá; xôi; lẩu; cháo; ốc; nướng; hải sản"),
            ("node/7755262311", "mì; nướng"),
            ("node/8083770306", "nướng"),
            ("node/8446491619", "bún; miến; cháo; nướng; vịt"),
            ("node/8746891272", "lẩu"),
            ("node/8906129445", "món âu"),
            ("node/10098130619", "bánh mì; đồ hàn"),
            ("node/10098130620", "đồ hàn"),
            ("node/10098130621", "đồ hàn"),
            ("node/10098130622", "đồ hàn"),
            ("node/10225121259", "hải sản"),
            ("node/10298693326", "bánh ngọt"),
            ("node/11168787972", "gà rán; đồ nhật"),
            ("node/11218013237", "nướng; cơm; trà; chè"),
            ("node/11301609147", "bún; lẩu; nướng; cơm; món âu"),
            ("node/11430174834", "bún; bún chả; nem; nem cuốn; bar"),
            ("node/11505669842", "bún; bún chả; bún cá; bánh mì; bánh đa cua; nem; nem rán; nem cua bể; lẩu"),
            ("node/11529627513", "bún; lẩu; cháo; nướng; hải sản; bia"),
            ("node/11564316618", "cơm"),
            ("node/11568902930", "bún; bún đậu"),
            ("node/11569613664", "cà phê; trà; kem"),
            ("node/11625397934", "lẩu; nướng; chè"),
        };

        private static readonly (string Ref, string Hours)[] HoursRows =
        {
            ("node/7123582887", "Mo-Su 07:00-23:00"),
            ("node/7176669037", "Mo-Su 09:00-23:00"),
            ("node/7612528482", "Mo-Su 08:00-22:00"),
            ("node/7755262311", "Mo-Su 10:00-21:00"),
            ("node/8083770306", "Mo-Su 10:00-23:00"),
            ("node/8446491619", "Mo-Su 06:00-20:00"),
            ("node/8746891272", "Mo-Su 06:30-22:00"),
            ("node/8861967414", "Mo-Su 06:30-14:00,17:30-21:30"),
            ("node/8906129445", "Mo-Su 11:00-23:00"),
            ("node/10098130619", "Mo-Su 10:00-22:00"),
            ("node/10098130620", "Mo-Su 10:00-21:30"),
            ("node/10098130621", "Mo-Su 10:00-21:30"),
            ("node/10098130622", "Mo-Su 10:00-21:30"),
            ("node/10225121259", "Mo-Su 10:00-22:00"),
            ("node/10298693326", "Mo-Su 15:00-19:00"),
            ("node/11218013237", "Mo-Su 10:00-14:00,17:00-22:00"),
            ("node/11301609147", "Mo-Su 10:00-14:00,17:00-21:30"),
            ("node/11430174834", "Mo-Su 07:00-22:00"),
            ("node/11505669842", "Mo-Sa 09:30-21:00; Su 09:30-15:00"), // An Biên Eatery — Chủ nhật đóng sớm, ghi tay (pasgo)
            ("node/11564316618", "Mo-Su 09:00-22:00"),
        };

        private static readonly string[] ClosedRefs =
        {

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
