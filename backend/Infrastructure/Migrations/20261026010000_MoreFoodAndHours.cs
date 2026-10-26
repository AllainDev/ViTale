using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Dữ liệu quán ăn 10/2026:
    /// 1. Thêm 9 quán (Tây Hồ / Ba Đình / Long Biên, nhiều món chay, phở, bún riêu, cà phê, món Ý) — MiniMax tìm,
    ///    Claude soát: tải lại từng bài báo kiểm đoạn trích nguyên văn + tên + địa chỉ, rồi đối chiếu Google Maps
    ///    (đang mở, đúng số nhà; 2 quán báo "còn mở" nhưng Maps ghi đóng vĩnh viễn đã bị loại). Toạ độ + giờ từ Maps.
    /// 2. Giờ mở cửa (opening_hours) cho 71 quán đã có, lấy từ Google Maps 25/10/2026.
    /// 3. Tắt (is_active=false, không xoá) 4 quán không còn hoạt động:
    ///   - Cosa Nostra – 24 Tông Đản: Không còn trên Google Maps; 24 Tông Đản nay là quán khác (Chả cá Hàng Sơn)
    ///   - Cộng Cà Phê – 17 Triệu Việt Vương: Không còn chi nhánh ở 17 Triệu Việt Vương trên Google Maps (chỉ thấy chi nhánh khác)
    ///   - Maison de Tet Décor – 58 Từ Hoa: Google Maps: Permanently closed (25/10/2026)
    ///   - Xôi Bàn Thờ – 546 Đê La Thành: Google Maps: Temporarily closed (25/10/2026)
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261026010000_MoreFoodAndHours")]
    public partial class MoreFoodAndHours : Migration
    {
        private sealed record Place(string Name, string Address, string Source, string Aliases,
            double Lat, double Lon, string Hours,
            string KeywordsVi, string QuestionVi, string AnswerVi,
            string KeywordsEn, string QuestionEn, string AnswerEn);

        private static readonly Place[] Places =
        {
            new("Phở gà Tiến", "103 Nguyễn Trường Tộ", "https://dantri.com.vn/du-lich/bon-quan-pho-noi-tieng-du-khach-nen-thu-khi-toi-tham-ha-noi-vao-dip-29-20260901110740129.htm", null, 21.0430566, 105.8436249, "Mo,Tu,We,Th,Fr,Sa,Su 06:00-13:00",
                "Phở gà Tiến, phở gà, phở gà ngon Hà Nội, Michelin, Nguyễn Trường Tộ, Ba Đình",
                "Ăn phở gà ở đâu ngon? Phở gà Tiến",
                "Phở gà Tiến ở 103 Nguyễn Trường Tộ có truyền thống bán phở hơn 40 năm và đã 3 lần vào danh sách Michelin Selected, trong đó có 2 năm liên tiếp 2025 và 2026. Quán dùng gà mái 2–3 kg lấy từ mối quen ở Sơn Tây, Phú Thọ, Hòa Bình; nước phở chỉ nêm nước mắm, hành khô và gừng nướng, không quế, hồi hay mì chính. Có phở đùi, phở lườn, phở cánh và miến gà.",
                "Pho Ga Tien, chicken pho, best chicken pho Hanoi, Michelin, Nguyen Truong To, Ba Dinh",
                "Where can I eat good chicken pho? Pho Ga Tien",
                "Phở gà Tiến at 103 Nguyễn Trường Tộ has been serving pho for over 40 years and has made the Michelin Selected list three times, including 2025 and 2026 in a row. It uses 2–3 kg hens from trusted suppliers in Sơn Tây, Phú Thọ and Hòa Bình, and seasons the broth only with fish sauce, dried shallots and grilled ginger — no cinnamon, star anise or MSG. Choose thigh, breast or wing, or chicken glass noodles."),
            new("Phở Hồ Lợi", "209 An Dương Vương", "https://dantri.com.vn/du-lich/bon-quan-pho-noi-tieng-du-khach-nen-thu-khi-toi-tham-ha-noi-vao-dip-29-20260901110740129.htm", null, 21.0874024, 105.806173, "Mo,Tu,We,Th,Fr,Sa,Su 05:30-13:30",
                "Phở Hồ Lợi, phở bò, phở sốt vang, phở xào lăn, An Dương Vương, Tây Hồ",
                "Quán phở bò nào đông khách ở Tây Hồ? Phở Hồ Lợi",
                "Phở Hồ Lợi ở 209 An Dương Vương bán khoảng 600 bát phở mỗi ngày, ngày đông nhất tới 800 bát. Thực đơn rất nhiều món: tái, chín, nạm, gầu tới sốt vang, xào lăn, phở lõi. Quán chứa hơn 70 khách nhưng cuối tuần vẫn luôn quá tải.",
                "Pho Ho Loi, beef pho, pho sot vang, stir-fried pho, An Duong Vuong, Tay Ho",
                "Which beef pho shop is popular in Tay Ho? Pho Ho Loi",
                "Phở Hồ Lợi at 209 An Dương Vương serves about 600 bowls of pho a day, up to 800 on its busiest days. The menu runs from rare, well-done, flank and brisket to wine-braised beef (sốt vang), stir-fried pho and phở lõi. It seats more than 70, yet weekends are always packed."),
            new("Nhà hàng chay Hồi", "81 Quán Thánh", "https://dantri.com.vn/du-lich/kham-pha-5-quan-chay-o-ha-noi-co-khong-gian-dep-do-an-tinh-te-20251007141635115.htm", "Chay Hồi, Hồi", 21.0425378, 105.8408984, "Mo,Tu,We,Th,Fr,Sa,Su 11:00-14:00,18:00-21:30",
                "Nhà hàng chay Hồi, đồ chay, nhà hàng chay, biệt thự Pháp, Quán Thánh, Ba Đình",
                "Nhà hàng chay nào đẹp ở Hà Nội? Nhà hàng chay Hồi",
                "Nhà hàng chay Hồi nằm trong căn biệt thự Pháp cổ hơn 100 tuổi ở 81 Quán Thánh. Bàn tiệc chay kết hợp món Âu – Á và món Việt ba miền; khách hay gọi khoai lang ngàn lớp sốt truffle, pizza chay, bún mẹt, gỏi đậu rồng, lẩu, nem cuốn và mỳ khoai lang trộn rau củ.",
                "Hoi vegetarian restaurant, vegetarian, vegan, French villa, Quan Thanh, Ba Dinh",
                "Is there a beautiful vegetarian restaurant in Hanoi? Hoi",
                "Hồi is a vegetarian restaurant in a French villa more than 100 years old at 81 Quán Thánh. Its menu mixes European and Asian dishes with food from all three regions of Vietnam; regulars order the thousand-layer sweet potato with truffle sauce, vegetarian pizza, bún mẹt, winged-bean salad, hotpot, fresh spring rolls and sweet-potato noodles with vegetables."),
            new("Nhà hàng chay Kasaya", "14 Hàng Than", "https://dantri.com.vn/du-lich/kham-pha-5-quan-chay-o-ha-noi-co-khong-gian-dep-do-an-tinh-te-20251007141635115.htm", "Kasaya", 21.0423948, 105.8471188, "Mo,Tu,We,Th,Fr,Sa,Su 10:00-21:00",
                "Nhà hàng chay Kasaya, Kasaya, đồ chay, bún riêu chay, nem chay, Hàng Than",
                "Ăn chay ở đâu gần phố cổ? Nhà hàng chay Kasaya",
                "Nhà hàng chay Kasaya ở 14 Hàng Than từng đón Bộ trưởng Tài chính Mỹ Janet Yellen trong chuyến thăm Việt Nam năm 2023. Món được nhiều khách yêu thích là bún riêu chay, nem chay và nấm hấp lá sen. Không gian kết hợp hiện đại với truyền thống: bàn ghế gỗ, bình phong, câu đối.",
                "Kasaya vegetarian restaurant, vegetarian, vegan, vegetarian crab noodle soup, Hang Than",
                "Where can I eat vegetarian near the Old Quarter? Kasaya",
                "Kasaya, a vegetarian restaurant at 14 Hàng Than, hosted US Treasury Secretary Janet Yellen during her 2023 visit to Vietnam. Favourites are vegetarian bún riêu, vegetarian spring rolls and mushrooms steamed in lotus leaf. The dining room blends modern and traditional touches: wooden tables, folding screens and calligraphy couplets."),
            new("Chay Delek", "18 Hàn Thuyên", "https://vnexpress.net/5-nha-hang-chay-voi-phong-cach-khac-biet-cho-mua-vu-lan-o-ha-noi-5111132.html", "Delek", 21.0188517, 105.8570962, "Mo,Tu,We,Th,Fr,Sa,Su 10:00-22:00",
                "Chay Delek, Delek, đồ chay, set menu chay, Hàn Thuyên",
                "Nhà hàng chay nào phục vụ theo set? Chay Delek",
                "Chay Delek ở 18 Hàn Thuyên phục vụ theo set 5 hoặc 6 món (súp, khai vị, salad, món chính, tráng miệng), khách có thể gọi thêm món lẻ trong thực đơn 19 món. Nguyên liệu thay đổi theo mùa và dùng trong ngày. Tên quán lấy từ \"Tashi Delek\" — câu chào chúc may mắn của người Tây Tạng.",
                "Chay Delek, Delek, vegetarian, vegan, vegetarian set menu, Han Thuyen",
                "Which vegetarian restaurant serves set menus? Chay Delek",
                "Chay Delek at 18 Hàn Thuyên serves 5- or 6-course sets (soup, starter, salad, main, dessert), and you can add dishes from a 19-item menu. Ingredients change with the seasons and are used the same day. The name comes from \"Tashi Delek\", a Tibetan greeting wishing good luck."),
            new("Bún riêu Cửa Bắc", "60 Cửa Bắc", "https://dantri.com.vn/du-lich/le-quyen-me-man-quan-bun-rieu-ha-noi-thuong-xuyen-ghe-moi-dip-ra-bac-20250426103643984.htm", null, 21.0437975, 105.8427676, null,
                "Bún riêu Cửa Bắc, bún riêu, bún riêu cua, lẩu riêu cua, Cửa Bắc, Ba Đình",
                "Ăn bún riêu cua ở đâu? Bún riêu Cửa Bắc",
                "Bún riêu Cửa Bắc ở 60 Cửa Bắc bán chính món bún riêu cua — vị thanh, béo, ngọt dịu kiểu Hà Nội — hơn 200 bát mỗi ngày, đông nhất buổi trưa 12–13 giờ. Đi nhóm có thể gọi set lẩu riêu cua cho 2–3 người.",
                "Bun Rieu Cua Bac, bun rieu, crab noodle soup, crab hotpot, Cua Bac, Ba Dinh",
                "Where can I eat crab noodle soup (bún riêu)? Bun Rieu Cua Bac",
                "Bún riêu Cửa Bắc at 60 Cửa Bắc focuses on Hanoi crab noodle soup — light, rich and gently sweet — selling over 200 bowls a day, busiest at lunch from 12 to 1 pm. Groups can order a crab hotpot set for 2–3 people."),
            new("Cugini", "67 Tô Ngọc Vân", "https://vnexpress.net/8-dia-chi-do-au-cho-gia-dinh-doi-gio-cuoi-tuan-o-ha-noi-5109086.html", null, 21.0678917, 105.8225195, "Mo,Tu,Th,Fr 17:30-21:30; We off; Sa,Su 11:30-13:30,17:30-21:30",
                "Cugini, món Ý, nhà hàng Ý, chef's bistro, Tô Ngọc Vân, Tây Hồ, hồ Tây",
                "Ăn món Ý ở Tây Hồ? Cugini",
                "Cugini ở 67 Tô Ngọc Vân theo mô hình chef's bistro, tập trung món Ý hiện đại. Nhà hàng có khu ngồi ngoài trời và tầng hai, hợp cho bữa tối thư thả ở khu hồ Tây với gia đình, bạn bè hay hẹn hò.",
                "Cugini, Italian food, Italian restaurant, chef's bistro, To Ngoc Van, Tay Ho, West Lake",
                "Where can I eat Italian food near West Lake? Cugini",
                "Cugini at 67 Tô Ngọc Vân is a chef's bistro focused on modern Italian food. It has outdoor seating and an upstairs floor — good for a relaxed dinner around West Lake with family, friends or a date."),
            new("Thu Garden Cafe", "19 ngõ 67 Tô Ngọc Vân", "https://vnexpress.net/8-quan-ca-phe-san-vuon-de-tan-huong-thu-ha-noi-5125038.html", "Thu Garden", 21.0659926, 105.8234949, "Mo,Tu,We,Th,Fr,Sa,Su 07:00-22:00",
                "Thu Garden Cafe, cà phê sân vườn, cà phê Tây Hồ, Tô Ngọc Vân",
                "Quán cà phê sân vườn nào yên tĩnh ở Tây Hồ? Thu Garden Cafe",
                "Thu Garden Cafe ở 19 ngõ 67 Tô Ngọc Vân nổi bật với khu vườn xanh nhiều tầng cây, những khoảng sân nhỏ và bàn ghế đặt gần thiên nhiên. Không gian nhỏ, khá riêng tư, hợp ngồi lâu trò chuyện, đọc sách hoặc làm việc.",
                "Thu Garden Cafe, garden cafe, coffee Tay Ho, To Ngoc Van",
                "Is there a quiet garden cafe in Tay Ho? Thu Garden Cafe",
                "Thu Garden Cafe at 19 ngõ 67 Tô Ngọc Vân stands out for its leafy, multi-level garden, little courtyards and tables set close to the greenery. It is small and fairly private — a place to linger over a chat, a book or some work."),
            new("Dieu House", "20 ngõ 465 Ngọc Thụy", "https://vnexpress.net/8-quan-ca-phe-san-vuon-de-tan-huong-thu-ha-noi-5125038.html", "Dieu House Bar & Coffee, Dieuhouse", 21.0650764, 105.8663951, "Mo,We,Th,Fr 08:20-22:00; Tu off; Sa,Su 08:20-22:30",
                "Dieu House, Dieuhouse, cà phê sân vườn, cocktail, Ngọc Thụy, Long Biên, ven sông",
                "Quán cà phê ven sông nào đẹp ở Long Biên? Dieu House",
                "Dieu House ở 20 ngõ 465 Ngọc Thụy nằm trên mảnh đất hình tam giác ven sông, nổi bật với bức tường vàng mộc, mái ngói nâu, nhà gỗ và đồ trang trí sưu tầm từ nhiều nơi. Đồ uống có cocktail, cà phê và trà.",
                "Dieu House, Dieuhouse, garden cafe, cocktails, Ngoc Thuy, Long Bien, riverside",
                "Is there a pretty riverside cafe in Long Bien? Dieu House",
                "Dieu House at 20 ngõ 465 Ngọc Thụy sits on a triangular riverside plot, with rustic yellow walls, brown tiled roofs, wooden houses and decorations collected from many places. Drinks include cocktails, coffee and tea."),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var p in Places)
            {
                var topic = $"{p.Name} – {p.Address}";
                Insert(migrationBuilder, p, topic, "vi", p.QuestionVi, p.AnswerVi, p.KeywordsVi);
                Insert(migrationBuilder, p, topic, "en", p.QuestionEn, p.AnswerEn, p.KeywordsEn);
            }

            // Cùng topic cho cả bài vi lẫn en.
            migrationBuilder.Sql("""
                UPDATE hanoi_knowledge h SET opening_hours = v.hours
                FROM (VALUES
                    ('1946 Cửa Bắc – 3 ngõ Yên Thành', 'Mo,Tu,Th,Fr,Sa,Su 10:30-22:30; We 10:00-22:30'),
                    ('Bia Hải Xồm – 5 Phan Kế Bính', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-23:30'),
                    ('Bà Lương – Bún & Lẩu ốc – 195 Khương Thượng', 'Mo,Tu,We,Th,Fr,Sa,Su 08:00-23:00'),
                    ('Bánh cuốn Bà Hoành – 66 Tô Hiến Thành', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-20:00'),
                    ('Bánh cuốn Bà Xuân – 16 Hòe Nhai', 'Mo,Tu,We,Th,Fr,Sa,Su 06:30-13:30,15:30-23:00'),
                    ('Bánh cuốn Thanh Vân – 14 Hàng Gà', 'Mo,Tu,We,Th,Fr,Sa,Su 07:00-13:30,17:00-21:00'),
                    ('Bánh cuốn đêm Cô Lan – ngõ 109 Tôn Đức Thắng', 'Mo,Tu,We,Th,Fr,Sa,Su 21:00-04:00'),
                    ('Bánh cốm Nguyên Ninh – 11 Hàng Than', 'Mo,Tu,We,Th,Fr,Sa,Su 00:00-24:00'),
                    ('Bánh gối Gốc Đa – 52 Lý Quốc Sư', 'Mo,Tu,We,Th,Fr,Sa,Su 09:00-21:00'),
                    ('Bánh mì Hàng Gai – 62 Hàng Gai', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-09:00'),
                    ('Bánh mì Phố Huế – 118 Phố Huế', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-18:00'),
                    ('Bánh tôm Hòa Nhã – 49 ngõ 50 Đặng Thai Mai', 'Mo,Tu,We,Th,Fr,Sa 08:00-20:00; Su 08:30-20:00'),
                    ('Bánh đa trộn Hàng Chĩnh – 17 Hàng Chĩnh', 'Mo,Tu,We,Th,Fr,Sa,Su 11:00-17:00'),
                    ('Bánh đúc nóng bà Nội – 8 ngõ 8B Lê Ngọc Hân', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-21:00'),
                    ('Bò Tơ Quán Mộc – 102 Thái Thịnh', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-23:00'),
                    ('Bún Chả Ta – 21 Nguyễn Hữu Huân', 'Mo,Tu,We,Th,Fr,Sa,Su 08:00-22:00'),
                    ('Bún bò Nam Bộ Bách Phương – 75 Hàng Điếu', 'Mo,Tu,We,Th,Fr,Sa,Su 07:30-22:30'),
                    ('Bún bò Nam Bộ ông Hòa – 12 ngõ 111 Khương Thượng', 'Mo,Tu,We,Th,Fr,Sa,Su 07:00-21:30'),
                    ('Bún bò công chúa – ngõ 35 Kim Mã Thượng', 'Mo,Tu,We,Th,Fr,Sa,Su 09:00-22:00'),
                    ('Bún chả 38 Mai Hắc Đế – 38 Mai Hắc Đế', 'Mo,Tu,We,Th,Fr,Sa,Su 09:30-15:00'),
                    ('Bún chả Chan – 114 Mai Hắc Đế', 'Mo,Tu,We,Th,Fr,Sa,Su 11:00-16:00'),
                    ('Bún chả Hương Liên – 24 Lê Văn Hưu', 'Mo,Tu,We,Th,Fr,Sa,Su 08:00-20:00'),
                    ('Bún chả Tuyết 34 – 34 Hàng Than', 'Mo,Tu,We,Th,Fr,Sa,Su 08:30-17:30'),
                    ('Bún chả nem cua bể Hàng Mã – 59 Hàng Mã', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-15:00'),
                    ('Bún chả Đắc Kim – 1 Hàng Mành', 'Mo,Tu,We,Th,Fr,Sa,Su 09:00-21:00'),
                    ('Bún cá chấm Bà Tâm – 80 Láng Hạ', 'Mo,Tu,We,Th,Fr,Sa,Su 07:00-21:30'),
                    ('Bún riêu Huyền Thu – 2F Quang Trung', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-15:00'),
                    ('Bún riêu Hàng Bạc – 11 Hàng Bạc', 'Mo,Tu,We,Th,Fr,Sa,Su 07:00-20:00'),
                    ('Bún thang Bà Đức – 48 Cầu Gỗ', 'Mo,Tu,We,Th,Fr,Sa,Su 17:00-22:00'),
                    ('Bún thang Bà Ẩm – 37 Cửa Nam', 'Mo,Tu,We,Th,Fr,Sa,Su 06:30-14:00,17:00-21:00'),
                    ('Bún đậu Gốc Đa – 4 Ngõ Gạch', 'Mo,Tu,We,Th,Fr,Sa,Su 07:30-23:00'),
                    ('Bún đậu Hàng Khay – ngõ 31 Hàng Khay', 'Mo 00:00-24:00; Tu,We,Th,Fr,Sa,Su 09:00-21:00'),
                    ('Cháo sườn Bà Lợi Còng – 39 Hàng Điếu', 'Mo,Tu,We,Th,Fr,Sa,Su 06:30-17:30'),
                    ('Cháo sườn Huyền Anh – 14 Đồng Xuân', 'Mo,Tu,We,Th,Fr,Sa,Su 12:00-03:00'),
                    ('Chè Bốn Mùa – 4 Hàng Cân', 'Mo,Tu,We,Th,Fr,Sa,Su 09:30-23:00'),
                    ('Chả rươi Hằng Béo – 244 Lò Đúc', 'Mo,Tu,We,Th,Fr,Sa,Su 09:30-13:30,17:00-20:00'),
                    ('Cà phê Giảng – 39 Nguyễn Hữu Huân', 'Mo,Tu,We,Th,Fr,Sa,Su 07:00-22:30'),
                    ('Cà phê Lâm – 60 Nguyễn Hữu Huân', 'Mo,Tu,We,Th,Fr,Sa,Su 07:00-22:00'),
                    ('Cà phê Đinh – 13 Đinh Tiên Hoàng', 'Mo,Tu,We,Th,Fr,Sa,Su 07:00-22:00'),
                    ('Cơm gà 123 – 55 Phố Huế', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-21:00'),
                    ('Hanoi Garden – 36 Hàng Mành', 'Mo,Tu,We,Th,Fr,Sa,Su 11:00-14:00,17:00-22:00'),
                    ('Hibana by Koki – 11 Lê Phụng Hiểu', 'Mo,Su off; Tu,We,Th,Fr,Sa 11:30-13:30,18:00-22:00'),
                    ('Highway4 – 5 Hàng Tre', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-22:30'),
                    ('Hà Thành Mansion – 14 Ngô Văn Sở', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-14:00,17:00-22:00'),
                    ('Kem Tràng Tiền – 18 Hàng Bài', 'Mo,Tu,We,Th,Fr,Sa,Su 08:00-23:00'),
                    ('Lamai Garden – 36B Đê Quai', 'Mo,Tu,We,Th 18:00-23:30; Fr 11:00-15:00,18:00-23:30; Sa,Su off'),
                    ('Luk Lak – 4A Lê Thánh Tông', 'Mo,Tu,We,Th,Fr,Sa,Su 07:30-22:00'),
                    ('Lươn O Quế – 111 Láng Hạ', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-14:00,17:00-21:00'),
                    ('Miến lươn Chân Cầm – 1 Chân Cầm', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-22:00'),
                    ('Miến lươn Đông Thịnh – 87 Hàng Điếu', 'Mo,Tu,We,Th,Fr,Sa,Su 06:30-22:00'),
                    ('Miến lươn Đồng – 42 Thái Hà', 'Mo,Tu,We,Th,Fr,Sa,Su 07:00-22:00'),
                    ('Mr Bảy Miền Tây – 79 Hàng Điếu', 'Mo,Tu,We,Th,Fr 11:00-23:00; Sa,Su 11:30-23:00'),
                    ('Nhà hàng Bánh tôm Hồ Tây – 1 Thanh Niên', 'Mo,Tu,We,Th,Fr,Sa,Su 09:00-21:00'),
                    ('Nhà hàng Cầu Gỗ – 9 Đinh Tiên Hoàng', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-22:00'),
                    ('Phở Khôi Hói – 50 Hàng Vải', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-21:00'),
                    ('Phở Thìn – 13 Lò Đúc', 'Mo,Tu,We,Th,Fr,Sa,Su 05:00-22:00'),
                    ('Phở cuốn Hưng Bền – 118 Trấn Vũ', 'Mo,Tu,We,Th,Fr,Sa,Su 09:00-23:00'),
                    ('Phở cuốn Hương Mai – 25 Ngũ Xã', 'Mo,Tu,We,Th,Fr,Sa,Su 08:30-21:30'),
                    ('Phở gà Châm – 64-68 Yên Ninh', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-14:00'),
                    ('Phở gà Nguyệt – 5B Phủ Doãn', 'Mo,Tu,We,Th,Fr,Sa,Su 06:30-00:00'),
                    ('Quán Ăn Ngon – 18 Phan Bội Châu', 'Mo,Tu,We,Th,Fr,Sa,Su 06:30-22:00'),
                    ('T.U.N.G dining – 2C Quang Trung', 'Mo off; Tu,We,Th,Fr,Sa,Su 18:00-23:00'),
                    ('The East – 5B Tống Duy Tân', 'Mo,Tu,We,Th,Fr,Sa,Su 11:00-14:30,17:30-22:00'),
                    ('Vua Chả Cá – 76A Mai Hắc Đế', 'Mo,Tu,We,Th,Fr,Sa,Su 10:30-22:00'),
                    ('Xôi Bự – 61 Lò Đúc', 'Mo,Tu,We,Th,Fr,Sa,Su 06:30-22:30'),
                    ('Xôi Yến – 35B Nguyễn Hữu Huân', 'Mo,Tu,We,Th,Fr,Sa,Su 06:00-00:00'),
                    ('Xôi chè Bà Thìn – 1 Bát Đàn', 'Mo,Tu,We,Th,Fr,Sa,Su 08:15-23:00'),
                    ('Xới Cơm – 107 ngõ 36 Láng Hạ', 'Mo,Tu,We,Th 10:00-14:00,17:00-21:00; Fr,Sa,Su 10:00-14:00,17:00-21:30'),
                    ('Ưu Đàm Chay – 55 Nguyễn Du', 'Mo,Tu,We,Th,Fr,Sa,Su 10:00-22:00'),
                    ('Ốc Dì Tú – 144C Quán Thánh', 'Mo,Tu,We,Th,Fr,Sa,Su 10:30-22:00'),
                    ('Ốc Vi Saigon – 21 Gia Ngư', 'Mo,Tu,We,Th,Fr,Sa,Su 10:30-22:00')
                ) AS v(topic, hours)
                WHERE h.category = 'food' AND h.topic = v.topic;
                """);

            migrationBuilder.Sql("""
                UPDATE hanoi_knowledge h SET is_active = false
                FROM (VALUES
                    ('Cosa Nostra – 24 Tông Đản'),
                    ('Cộng Cà Phê – 17 Triệu Việt Vương'),
                    ('Maison de Tet Décor – 58 Từ Hoa'),
                    ('Xôi Bàn Thờ – 546 Đê La Thành')
                ) AS v(topic)
                WHERE h.category = 'food' AND h.topic = v.topic;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var topics = string.Join(", ", Places.Select(p => Q($"{p.Name} – {p.Address}")));
            migrationBuilder.Sql($"DELETE FROM hanoi_knowledge WHERE category = 'food' AND topic IN ({topics});");
            migrationBuilder.Sql("UPDATE hanoi_knowledge SET opening_hours = NULL WHERE category = 'food';");
            migrationBuilder.Sql("""
                UPDATE hanoi_knowledge h SET is_active = true
                FROM (VALUES
                    ('Cosa Nostra – 24 Tông Đản'),
                    ('Cộng Cà Phê – 17 Triệu Việt Vương'),
                    ('Maison de Tet Décor – 58 Từ Hoa'),
                    ('Xôi Bàn Thờ – 546 Đê La Thành')
                ) AS v(topic)
                WHERE h.category = 'food' AND h.topic = v.topic;
                """);
        }

        private static void Insert(MigrationBuilder mb, Place p, string topic, string language,
            string question, string answer, string keywords) =>
            mb.Sql($"""
                INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at,
                                             aliases, latitude, longitude, opening_hours)
                VALUES ('{Guid.CreateVersion7()}', 'food', {Q(topic)}, {Q(question)}, {Q(answer)},
                        {Q(keywords)}, {Q(language)}, {Q(p.Source)}, true, now(),
                        {(p.Aliases is null ? "NULL" : Q(p.Aliases))}, {p.Lat.ToString(System.Globalization.CultureInfo.InvariantCulture)},
                        {p.Lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {(p.Hours is null ? "NULL" : Q(p.Hours))});
                """);

        /// <summary>Chuỗi SQL literal ('' thay cho ').</summary>
        private static string Q(string value) => $"'{value.Replace("'", "''")}'";
    }
}
