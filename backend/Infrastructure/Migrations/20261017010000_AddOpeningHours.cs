using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Cột opening_hours (dạng "Mo-Su 06:00-10:00; Mo off", đọc bởi Application.Services.OpeningHours) —
    /// NearbyPlaces xếp quán đang đóng xuống cuối và báo giờ mở lại. Dữ liệu giờ đổ ở migration sau.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261017010000_AddOpeningHours")]
    public partial class AddOpeningHours : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE hanoi_knowledge ADD COLUMN opening_hours text;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE hanoi_knowledge DROP COLUMN opening_hours;");
        }
    }
}
