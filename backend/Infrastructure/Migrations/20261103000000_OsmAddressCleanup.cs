using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// 3 quán danh bạ OSM có địa chỉ đầy đủ kiểu "…, Hoàn Kiếm, Hà Nội, Vietnam" ⇒ link 📍 thành "…, Hà Nội, Vietnam, Hà Nội"
    /// và model đọc lại cả chuỗi. Rút về dạng "số + phố" như các quán khác (server tự thêm ", Hà Nội").
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261103000000_OsmAddressCleanup")]
    public partial class OsmAddressCleanup : Migration
    {
        private static readonly (string Ref, string Old, string New)[] Rows =
        {
            ("node/1671744985", "12 12 Hàng Gà, Hoàn Kiếm, Hà Nội, Việt Nam", "12 Hàng Gà"),
            ("node/5242789221", "12 Hàng Điếu, Cửa Đông, Hoàn Kiếm, Hà Nội, Vietnam", "12 Hàng Điếu"),
            ("node/11430174834", "35 Van Mieu, Hà Nội, VN 10000", "35 Văn Miếu"),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            static string Q(string s) => "'" + s.Replace("'", "''") + "'";
            foreach (var (sourceRef, old, address) in Rows)
                migrationBuilder.Sql($"UPDATE food_places SET address = {Q(address)} WHERE source_ref = {Q(sourceRef)} AND address = {Q(old)};");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            static string Q(string s) => "'" + s.Replace("'", "''") + "'";
            foreach (var (sourceRef, old, address) in Rows)
                migrationBuilder.Sql($"UPDATE food_places SET address = {Q(old)} WHERE source_ref = {Q(sourceRef)} AND address = {Q(address)};");
        }
    }
}
