using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Thêm cột aliases (tên gọi khác của quán ⇒ PlaceLinks gắn được link khi model viết tên ngắn) và
    /// toạ độ latitude/longitude (NearbyPlaces gợi ý quán gần khách). Toạ độ lấy từ trang địa điểm
    /// Google Maps của từng quán, 10/2026.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261016040000_AddPlaceLocations")]
    public partial class AddPlaceLocations : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE hanoi_knowledge
                    ADD COLUMN aliases text,
                    ADD COLUMN latitude double precision,
                    ADD COLUMN longitude double precision;
                """);
            // Cùng topic cho cả bài vi lẫn en.
            migrationBuilder.Sql("""
                UPDATE hanoi_knowledge h SET latitude = v.lat, longitude = v.lon, aliases = v.aliases
                FROM (VALUES
                    ('1946 Cửa Bắc – 3 ngõ Yên Thành', 21.042942, 105.8428883, 'Nhà hàng 1946'),
                    ('Bia Hải Xồm – 5 Phan Kế Bính', 21.0343465, 105.8115224, null),
                    ('Bà Lương – Bún & Lẩu ốc – 195 Khương Thượng', 21.002496, 105.8242059, 'Lẩu ốc Bà Lương, Bún ốc Bà Lương'),
                    ('Bánh cuốn Bà Hoành – 66 Tô Hiến Thành', 21.0135762, 105.8495642, null),
                    ('Bánh cuốn Bà Xuân – 16 Hòe Nhai', 21.0421987, 105.8477122, null),
                    ('Bánh cuốn Thanh Vân – 14 Hàng Gà', 21.0361078, 105.8469777, null),
                    ('Bánh cuốn đêm Cô Lan – ngõ 109 Tôn Đức Thắng', 21.0237123, 105.8325067, 'Bánh cuốn Cô Lan'),
                    ('Bánh cốm Nguyên Ninh – 11 Hàng Than', 21.0428213, 105.847137, null),
                    ('Bánh giò bà Mai – 58 Ngô Thì Nhậm', 21.016951, 105.8528762, null),
                    ('Bánh gối Gốc Đa – 52 Lý Quốc Sư', 21.0293406, 105.8492227, null),
                    ('Bánh mì Bảo Quyên – 8 Chả Cá', 21.0358464, 105.8490861, 'Bảo Quyên'),
                    ('Bánh mì Hàng Gai – 62 Hàng Gai', 21.0321104, 105.8500956, null),
                    ('Bánh mì Phố Huế – 118 Phố Huế', 21.0161695, 105.8513785, null),
                    ('Bánh tôm Hòa Nhã – 49 ngõ 50 Đặng Thai Mai', 21.0561533, 105.8197369, null),
                    ('Bánh đa cua chợ Châu Long – chợ Châu Long', 21.0441981, 105.8419435, null),
                    ('Bánh đa trộn Hàng Chĩnh – 17 Hàng Chĩnh', 21.0355216, 105.8537869, null),
                    ('Bánh đúc nóng bà Nội – 8 ngõ 8B Lê Ngọc Hân', 21.0167655, 105.8549757, null),
                    ('Bò Tơ Quán Mộc – 102 Thái Thịnh', 21.0082996, 105.8204392, null),
                    ('Bún Chả Ta – 21 Nguyễn Hữu Huân', 21.0343417, 105.854475, null),
                    ('Bún bò Nam Bộ Bách Phương – 75 Hàng Điếu', 21.0321585, 105.8469112, null),
                    ('Bún bò Nam Bộ ông Hòa – 12 ngõ 111 Khương Thượng', 21.004981, 105.8260504, null),
                    ('Bún bò công chúa – ngõ 35 Kim Mã Thượng', 21.0344648, 105.8131337, null),
                    ('Bún chả 38 Mai Hắc Đế – 38 Mai Hắc Đế', 21.0148772, 105.8508699, null),
                    ('Bún chả Chan – 114 Mai Hắc Đế', 21.0102238, 105.850733, null),
                    ('Bún chả Hương Liên – 24 Lê Văn Hưu', 21.0181373, 105.8538926, 'Bún chả Obama'),
                    ('Bún chả Tuyết 34 – 34 Hàng Than', 21.0413524, 105.8472754, 'Tuyết Bún Chả 34, Bún chả Tuyết'),
                    ('Bún chả nem cua bể Hàng Mã – 59 Hàng Mã', 21.036591, 105.8479711, null),
                    ('Bún chả Đắc Kim – 1 Hàng Mành', 21.0322493, 105.8482095, null),
                    ('Bún cá chấm Bà Tâm – 80 Láng Hạ', 21.0122964, 105.8117729, null),
                    ('Bún riêu Huyền Thu – 2F Quang Trung', 21.0249958, 105.8494728, null),
                    ('Bún riêu Hàng Bạc – 11 Hàng Bạc', 21.0336911, 105.8534673, null),
                    ('Bún thang Bà Đức – 48 Cầu Gỗ', 21.0323458, 105.852837, null),
                    ('Bún thang Bà Ẩm – 37 Cửa Nam', 21.0278733, 105.8431916, null),
                    ('Bún đậu Gốc Đa – 4 Ngõ Gạch', 21.0363591, 105.8506153, null),
                    ('Bún đậu Hàng Khay – ngõ 31 Hàng Khay', 21.025435, 105.8522245, null),
                    ('Cháo sườn Bà Lợi Còng – 39 Hàng Điếu', 21.0328258, 105.846997, null),
                    ('Cháo sườn Huyền Anh – 14 Đồng Xuân', 21.0380139, 105.8486564, null),
                    ('Chè Bốn Mùa – 4 Hàng Cân', 21.0351192, 105.8494011, null),
                    ('Chả rươi Hằng Béo – 244 Lò Đúc', 21.0096181, 105.8605866, null),
                    ('Cosa Nostra – 24 Tông Đản', 21.030182, 105.8564219, null),
                    ('Cà phê Giảng – 39 Nguyễn Hữu Huân', 21.0334664, 105.854518, 'Café Giảng, Cafe Giảng, Giang Cafe'),
                    ('Cà phê Lâm – 60 Nguyễn Hữu Huân', 21.0332749, 105.8542999, 'Café Lâm, Cafe Lâm'),
                    ('Cà phê Đinh – 13 Đinh Tiên Hoàng', 21.0320036, 105.8521694, 'Café Đinh, Cafe Đinh'),
                    ('Cơm gà 123 – 55 Phố Huế', 21.0179855, 105.8517693, null),
                    ('Cộng Cà Phê – 17 Triệu Việt Vương', 21.017572, 105.8504711, 'Cộng Cafe, Cong Caphe'),
                    ('Habakuk – ngõ 4 Phan Huy Chú', 21.0201784, 105.8576928, null),
                    ('Hanoi Garden – 36 Hàng Mành', 21.0315038, 105.8483171, null),
                    ('Hibana by Koki – 11 Lê Phụng Hiểu', 21.0257986, 105.8567589, 'Hibana'),
                    ('Highway4 – 5 Hàng Tre', 21.0335764, 105.8550723, 'Highway 4'),
                    ('Hà Thành Mansion – 14 Ngô Văn Sở', 21.0208965, 105.8490654, null),
                    ('Kem Thủy Tạ – 6 Lê Thái Tổ', 21.030845, 105.850678, null),
                    ('Kem Tràng Tiền – 18 Hàng Bài', 21.0245517, 105.8528136, null),
                    ('Lamai Garden – 36B Đê Quai', 21.0662366, 105.8356777, null),
                    ('Le Beaulieu – 15 Ngô Quyền', 21.0258999, 105.8556882, null),
                    ('Luk Lak – 4A Lê Thánh Tông', 21.0224921, 105.857444, null),
                    ('Lươn O Quế – 111 Láng Hạ', 21.0119729, 105.8121391, null),
                    ('Maison de Tet Décor – 58 Từ Hoa', 21.0587866, 105.8307423, null),
                    ('Miến lươn Chân Cầm – 1 Chân Cầm', 21.0304395, 105.8486898, null),
                    ('Miến lươn Đông Thịnh – 87 Hàng Điếu', 21.0318642, 105.8468695, null),
                    ('Miến lươn Đồng – 42 Thái Hà', 21.0105489, 105.8226727, null),
                    ('Mr Bảy Miền Tây – 79 Hàng Điếu', 21.0320859, 105.8469008, 'Mr Bảy'),
                    ('Nhà hàng Bánh tôm Hồ Tây – 1 Thanh Niên', 21.0474188, 105.8376998, null),
                    ('Nhà hàng Chào Bạn – 98 Tô Ngọc Vân', 21.0678447, 105.8223289, null),
                    ('Nhà hàng Cầu Gỗ – 9 Đinh Tiên Hoàng', 21.0320572, 105.8520689, null),
                    ('Phở Bát Đàn – 49 Bát Đàn', 21.0335096, 105.8462587, 'Phở Gia Truyền, Phở gia truyền Bát Đàn'),
                    ('Phở Khôi Hói – 50 Hàng Vải', 21.0357335, 105.8461831, null),
                    ('Phở Thìn – 13 Lò Đúc', 21.0181509, 105.8553388, null),
                    ('Phở bò Lâm – 48 Hàng Vải', 21.035768, 105.8464038, null),
                    ('Phở cuốn Hưng Bền – 118 Trấn Vũ', 21.0447157, 105.8412237, null),
                    ('Phở cuốn Hương Mai – 25 Ngũ Xã', 21.045959, 105.8411048, null),
                    ('Phở gà Châm – 64-68 Yên Ninh', 21.0422547, 105.8440381, null),
                    ('Phở gà Nguyệt – 5B Phủ Doãn', 21.0303228, 105.8477296, null),
                    ('Phở Ấu Triệu – 34 Ấu Triệu', 21.028885, 105.848626, null),
                    ('Pizza 4P''s Tràng Tiền – 43 Tràng Tiền', 21.0249846, 105.8542127, 'Pizza 4P''s, Pizza 4Ps'),
                    ('Quán Ăn Ngon – 18 Phan Bội Châu', 21.0263017, 105.8433763, null),
                    ('Sen Tây Hồ – 614 Lạc Long Quân', 21.0740324, 105.8169212, null),
                    ('T.U.N.G dining – 2C Quang Trung', 21.0269004, 105.8500153, 'TUNG dining'),
                    ('The East – 5B Tống Duy Tân', 21.0295053, 105.8439258, null),
                    ('Vien Dining – 3 ngõ Bà Triệu', 21.0125431, 105.8486699, null),
                    ('Vua Chả Cá – 76A Mai Hắc Đế', 21.0132951, 105.8509404, null),
                    ('Xôi Bàn Thờ – 546 Đê La Thành', 21.0235656, 105.8190683, null),
                    ('Xôi Bự – 61 Lò Đúc', 21.0159245, 105.8565431, null),
                    ('Xôi Yến – 35B Nguyễn Hữu Huân', 21.0337304, 105.85452, null),
                    ('Xôi chè Bà Thìn – 1 Bát Đàn', 21.0337238, 105.8478252, null),
                    ('Xới Cơm – 107 ngõ 36 Láng Hạ', 21.014329, 105.8131374, null),
                    ('Ưu Đàm Chay – 55 Nguyễn Du', 21.0187037, 105.8481346, 'Ưu Đàm'),
                    ('Ốc Dì Tú – 144C Quán Thánh', 21.0426079, 105.8416729, null),
                    ('Ốc Vi Saigon – 21 Gia Ngư', 21.0329861, 105.8529282, 'Ốc Vi')
                ) AS v(topic, lat, lon, aliases)
                WHERE h.category = 'food' AND h.topic = v.topic;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE hanoi_knowledge DROP COLUMN aliases, DROP COLUMN latitude, DROP COLUMN longitude;
                """);
        }
    }
}
