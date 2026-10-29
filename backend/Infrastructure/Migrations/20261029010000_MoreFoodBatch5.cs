using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Đợt 5 quán ăn (10/2026): +17 quán — cà phê (24/24 khu Tống Duy Tân, view Hồ Gươm, cà phê trứng, sân vườn,
    /// cổ trang), Cultra Taproom, cháo niêu Lò Đúc, phở Sướng, phở Ông Vui. Cùng quy trình MoreFoodBatch4. Loại: Mayfair Lounge,
    /// Chè Mười Sáu (Maps khác địa chỉ), Cà phê Nắng (không có trên Maps), Puku (tên và địa chỉ xa nhau trong bài), phở bò
    /// Lý Quốc Sư 40 Đinh Liệt (bài nguồn là tin tranh cãi, không giới thiệu quán), Gác / Trà và Cà phê thủ công (nguồn chỉ
    /// tả trang trí Trung thu). Sửa kèm bài A Bản (VI): "mèn mén" ⇒ "mèn mén (bột ngô đồ)" — live test bot bịa là "món lá dại".
    /// Toạ độ + giờ từ Google Maps 29/10/2026.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261029010000_MoreFoodBatch5")]
    public partial class MoreFoodBatch5 : Migration
    {
        private sealed record Place(string Name, string Address, string Source, string Aliases,
            double Lat, double Lon, string Hours,
            string KeywordsVi, string QuestionVi, string AnswerVi,
            string KeywordsEn, string QuestionEn, string AnswerEn);

        private static readonly Place[] Places =
        {
            new("Cultra Taproom", "30 Hàng Da", "https://dantri.com.vn/du-lich/quan-an-trong-nha-co-hon-100-nam-tuoi-o-ha-noi-vua-an-vua-nghe-hat-cheo-20260522224543238.htm", "Cultra Taproom - Rooftop Bar", 21.0305555, 105.8465596, "Mo,Tu,We,Th,Fr,Sa,Su 11:00-22:00",
                "Cultra Taproom, món Việt hiện đại, nhà cổ, mái ngói, rooftop, Hàng Da, phố cổ",
                "Quán món Việt hiện đại trong nhà cổ, ngồi trên mái ngói? Cultra Taproom",
                "Cultra Taproom ở 30 Hàng Da được dựng trên nền một ngôi nhà cổ hơn 100 năm tuổi. Ngoài không gian trong nhà, quán có chỗ ngồi cạnh mái ngói trên tầng ba — điều hiếm có giữa phố cổ. Nhiều món mang vị quen của ẩm thực Việt nhưng biến tấu kiểu hiện đại, hợp với nhóm khách trẻ và du khách nước ngoài. Mở 11h–22h.",
                "Cultra Taproom, modern Vietnamese food, old house, tiled roof, rooftop, Hang Da, Old Quarter",
                "Is there a modern Vietnamese place in an old house where you sit by the roof tiles? Cultra Taproom",
                "Cultra Taproom at 30 Hàng Da is built into a house more than 100 years old. Besides the indoor rooms there is seating beside the tiled roof on the third floor — rare in the Old Quarter. Many dishes take familiar Vietnamese flavours and give them a modern twist, popular with young locals and foreign visitors. Open 11:00–22:00."),
            new("Ban Công Cafe & Restaurant", "2 Đinh Liệt", "https://dantri.com.vn/du-lich/ha-noi-goi-y-5-quan-ca-phe-phu-hop-chup-anh-ao-dai-tu-hop-dau-nam-20260217235557011.htm", "Bancông Cafe, Ban Công Cafe", 21.0337234, 105.8519764, "Mo,Tu,We,Th,Fr,Sa,Su 08:00-23:00",
                "Ban Công Cafe, quán cà phê ban công, chụp ảnh, áo dài, cà phê, món Á Âu, Đinh Liệt, Hồ Gươm, phố cổ",
                "Quán cà phê có ban công chụp ảnh đẹp gần Hồ Gươm? Ban Công Cafe & Restaurant",
                "Ban Công Cafe & Restaurant ở 2 Đinh Liệt nổi tiếng với hiên và ban công làm điểm chụp ảnh — ngày cao điểm nhiều bạn trẻ mặc áo dài xếp hàng 15–20 phút để chụp; dịp xuân mặt tiền trang trí lụa đỏ, hoa giấy, tre xanh. Quán phục vụ cà phê, trà, nước ép và món Á – Âu; mở cả dịp Tết. Mở 8h–23h.",
                "Ban Cong Cafe, balcony cafe, photo spot, ao dai, coffee, Asian-European food, Dinh Liet, Hoan Kiem Lake, Old Quarter",
                "Is there a cafe with a photogenic balcony near Hoan Kiem Lake? Ban Cong Cafe & Restaurant",
                "Ban Công Cafe & Restaurant at 2 Đinh Liệt is known for its front terrace and balcony as a photo spot — at peak times young people in áo dài queue 15–20 minutes for a shot, and at Tết the façade is decked in red silk, paper flowers and bamboo. It serves coffee, tea, juices and Asian-European dishes, and stays open through Tết. Open 8:00–23:00."),
            new("Café Phố Cổ", "11 Hàng Gai", "https://dantri.com.vn/du-lich/ha-noi-goi-y-5-quan-ca-phe-phu-hop-chup-anh-ao-dai-tu-hop-dau-nam-20260217235557011.htm", "Cafe Phố Cổ, Cà phê Phố Cổ", 21.0322129, 105.8510511, "Mo,Tu,We,Th,Fr,Sa,Su 08:00-22:30",
                "Café Phố Cổ, cà phê trứng, view Hồ Gươm, sân thượng, biệt thự cổ, Hàng Gai, phố cổ",
                "Uống cà phê trứng ngắm Hồ Gươm ở đâu? Café Phố Cổ",
                "Café Phố Cổ ở 11 Hàng Gai nằm trong căn biệt thự hơn 100 năm tuổi, giữ gần nguyên kiến trúc cũ: tường vàng, cầu thang gỗ, khung cửa sổ nhìn xuống phố cổ. Tầng thượng có tầm nhìn ra hồ Hoàn Kiếm. Món được yêu thích là cà phê trứng. Chụp ảnh chuyên nghiệp với ê-kíp cần đặt lịch trước và có thu phí. Mở 8h–22h30.",
                "Cafe Pho Co, egg coffee, Hoan Kiem Lake view, rooftop, old villa, Hang Gai, Old Quarter",
                "Where can I drink egg coffee with a view of Hoan Kiem Lake? Cafe Pho Co",
                "Café Phố Cổ at 11 Hàng Gai sits in a villa over 100 years old that keeps its original look — yellow walls, wooden stairs and windows over the Old Quarter. The rooftop looks out to Hoàn Kiếm Lake. Egg coffee is the favourite. Professional photo shoots with a crew need booking ahead and are charged. Open 8:00–22:30."),
            new("Xofa Café & Bistro", "14 Tống Duy Tân", "https://dantri.com.vn/du-lich/top-5-quan-ca-phe-mo-xuyen-dem-tai-khu-vuc-hoan-kiem-20251227031138530.htm", "Xofa Cafe", 21.0293721, 105.8435468, "Mo,Tu,We,Th,Fr,Sa,Su 00:00-24:00",
                "Xofa Café, cà phê 24/24, cà phê mở xuyên đêm, học bài, làm việc, Tống Duy Tân, Hoàn Kiếm",
                "Quán cà phê mở 24/24 ở Hoàn Kiếm? Xofa Café & Bistro",
                "Xofa Café & Bistro ở 14 Tống Duy Tân mở 24/24: hai tòa nhà 2 tầng nối bằng khoảng sân nhỏ nhiều cây, yên tĩnh; những chiếc sofa êm được ví như \"phòng khách của những cú đêm\", hợp để làm việc, học bài tới sáng. Thực đơn có cà phê, nước ép, bánh ngọt, món nhẹ và món chính như cá hồi, sandwich, mỳ Ý, salad, súp.",
                "Xofa Cafe, 24-hour cafe, all-night cafe, study, work, Tong Duy Tan, Hoan Kiem",
                "Is there a 24-hour cafe in Hoan Kiem? Xofa Cafe & Bistro",
                "Xofa Café & Bistro at 14 Tống Duy Tân is open 24 hours: two two-storey buildings joined by a small leafy courtyard, quiet, with soft sofas called 'the night owls' living room' — good for working or studying until morning. The menu runs from coffee, juices and cakes to light bites and mains such as salmon, sandwiches, pasta, salads and soups."),
            new("Aroi Dessert Cafe", "9 Tống Duy Tân", "https://dantri.com.vn/du-lich/top-5-quan-ca-phe-mo-xuyen-dem-tai-khu-vuc-hoan-kiem-20251227031138530.htm", null, 21.0293024, 105.8437522, "Mo,Tu,We,Th,Fr,Sa,Su 00:00-24:00",
                "Aroi Dessert Cafe, cà phê 24/24, tráng miệng, board game, Tống Duy Tân, Hoàn Kiếm",
                "Quán cà phê 24/24 có board game? Aroi Dessert Cafe",
                "Aroi Dessert Cafe ở 9 Tống Duy Tân là quán cà phê mở 24/24, nhiều người tới học, làm việc hay thư giãn; quán có board game để chơi cùng bạn bè.",
                "Aroi Dessert Cafe, 24-hour cafe, desserts, board games, Tong Duy Tan, Hoan Kiem",
                "Is there a 24-hour cafe with board games? Aroi Dessert Cafe",
                "Aroi Dessert Cafe at 9 Tống Duy Tân is open 24 hours and popular for studying, working or relaxing; it also has board games to play with friends."),
            new("NYNA Coffee", "9 Nguyễn Khắc Cần", "https://dantri.com.vn/du-lich/top-5-quan-ca-phe-mo-xuyen-dem-tai-khu-vuc-hoan-kiem-20251227031138530.htm", "NYNA Coffee 24h", 21.0229327, 105.855407, "Mo,Tu,We,Th,Fr,Sa,Su 00:00-24:00",
                "NYNA Coffee, cà phê 24/24, matcha, trà thảo mộc, Nguyễn Khắc Cần, Hồ Gươm, Hoàn Kiếm",
                "Quán cà phê 24/24 gần Hồ Gươm? NYNA Coffee",
                "NYNA Coffee ở 9 Nguyễn Khắc Cần, cách Hồ Gươm một đoạn đi bộ ngắn, mở 24/24. Quán trang trí thay đổi theo mùa; thực đơn có cà phê sáng tạo, trà thảo mộc, đồ uống trái cây và matcha.",
                "NYNA Coffee, 24-hour cafe, matcha, herbal tea, Nguyen Khac Can, Hoan Kiem Lake",
                "Is there a 24-hour cafe near Hoan Kiem Lake? NYNA Coffee",
                "NYNA Coffee at 9 Nguyễn Khắc Cần, a short walk from Hoàn Kiếm Lake, is open 24 hours. Its decor changes with the seasons, and the menu has creative coffees, herbal teas, fruit drinks and matcha."),
            new("Cháo Niêu 63 Lò Đúc", "63 Lò Đúc", "https://vnexpress.net/5-quan-chao-dem-giu-am-cho-runner-o-ha-noi-4953959.html", "Quán Cháo Niêu 63, Cháo niêu Lò Đúc", 21.0156693, 105.8565984, "Mo,Tu,We,Th,Fr,Sa,Su 17:00-03:00",
                "Cháo niêu, cháo lòng, cháo thập cẩm, ăn đêm, Lò Đúc, Hai Bà Trưng",
                "Ăn cháo nóng đêm khuya ở đâu? Cháo Niêu 63 Lò Đúc",
                "Cháo Niêu ở 63 Lò Đúc nấu cháo trong niêu nhôm nhỏ đặt thẳng trên bếp, bưng ra vẫn còn sôi lục bục và giữ nóng tới thìa cuối. Cháo thập cẩm có tim, gan, cật, lòng, tràng. Quán bán từ chiều tối tới khoảng 3h sáng.",
                "Chao Nieu 63 Lo Duc, clay-pot congee, offal congee, late-night food, Lo Duc, Hai Ba Trung",
                "Where can I eat hot congee late at night? Chao Nieu 63 Lo Duc",
                "Cháo Niêu at 63 Lò Đúc cooks congee in small pots set right on the burner, so it arrives still bubbling and stays hot to the last spoonful. The mixed congee has heart, liver, kidney and intestines. Open from evening until about 3 a.m."),
            new("Three O'Clock", "9 Trần Nhân Tông", "https://vnexpress.net/5-quan-ca-phe-cho-runner-kham-pha-ha-noi-ve-dem-4946291.html", "THREE O'CLOCK", 21.0167404, 105.8507747, "Mo,Tu,We,Th,Fr,Sa,Su 00:00-24:00",
                "Three O'Clock, cà phê 24/24, trà sữa, sinh tố, bánh ngọt, Trần Nhân Tông, Hai Bà Trưng",
                "Quán cà phê rộng, sáng sủa ở Trần Nhân Tông? Three O'Clock",
                "Three O'Clock ở 9 Trần Nhân Tông có không gian sáng sủa, trẻ trung, nhiều bàn rộng và nhạc nhẹ. Thực đơn có cà phê, trà sữa, sinh tố, bánh ngọt. Quán mở 24/24.",
                "Three O'Clock, 24-hour cafe, milk tea, smoothies, cakes, Tran Nhan Tong, Hai Ba Trung",
                "Is there a bright, roomy cafe on Tran Nhan Tong? Three O'Clock",
                "Three O'Clock at 9 Trần Nhân Tông is bright and youthful, with large tables and soft music. The menu has coffee, milk tea, smoothies and cakes. Open 24 hours."),
            new("Waha Coffee", "49 Nguyễn Văn Giáp", "https://vnexpress.net/5-quan-ca-phe-chup-anh-trung-thu-tai-ha-noi-5117126.html", "WAHA COFFEE, Cà phê cổ trang Hà Nội", 21.0404664, 105.7615137, "Mo,Tu,We,Th,Fr,Sa,Su 07:00-22:00",
                "Waha Coffee, cà phê cổ trang, lầu gỗ, thuê trang phục, chụp ảnh cổ trang, Nguyễn Văn Giáp, Từ Liêm",
                "Quán cà phê cổ trang chụp ảnh ở Hà Nội? Waha Coffee",
                "Waha Coffee ở 49 Nguyễn Văn Giáp có khuôn viên rộng với kiến trúc lầu các bằng gỗ nhiều tầng, lối đi và cầu gỗ; mùa trung thu giăng lồng đèn cá chép. Quán cho thuê trang phục cho khách thích chụp ảnh cổ trang. Mở 7h–22h.",
                "Waha Coffee, period-style cafe, wooden pavilions, costume rental, historical photo shoot, Nguyen Van Giap, Tu Liem",
                "Is there a period-drama style cafe for photos in Hanoi? Waha Coffee",
                "Waha Coffee at 49 Nguyễn Văn Giáp has spacious grounds with multi-storey wooden pavilions, walkways and wooden bridges; at Mid-Autumn it hangs carp lanterns. It rents costumes for guests who like period-style photo shoots. Open 7:00–22:00."),
            new("Tranquil Cao Bá Quát", "19 Cao Bá Quát", "https://vnexpress.net/8-quan-ca-phe-san-vuon-de-tan-huong-thu-ha-noi-5125038.html", "Tranquil", 21.0300474, 105.83945, "Mo,Tu,Th,Fr,Sa,Su 08:00-22:00; We 13:00-22:00",
                "Tranquil, cà phê yên tĩnh, đọc sách, làm việc, sân vườn, Cao Bá Quát, Ba Đình",
                "Quán cà phê yên tĩnh để đọc sách? Tranquil Cao Bá Quát",
                "Tranquil ở 19 Cao Bá Quát thuộc hệ thống 4 quán cà phê ở Hà Nội, có sân vườn nhỏ nhiều cây, bài trí đơn giản. Quán rất yên tĩnh, hợp đọc sách, làm việc hay ngồi một mình — khách được nhắc không nói to. Thực đơn có trà, cà phê pha máy, matcha latte, waffle, kem.",
                "Tranquil, quiet cafe, reading, working, garden, Cao Ba Quat, Ba Dinh",
                "Is there a quiet cafe for reading? Tranquil Cao Ba Quat",
                "Tranquil at 19 Cao Bá Quát, one of four Tranquil cafes in Hanoi, has a small leafy garden and simple decor. It is very quiet — good for reading, working or sitting alone, and guests are asked not to talk loudly. The menu has tea, espresso coffee, matcha latte, waffles and ice cream."),
            new("Philo Garden", "11 ngõ 5 phố Từ Hoa", "https://vnexpress.net/8-quan-ca-phe-san-vuon-de-tan-huong-thu-ha-noi-5125038.html", "Philo Garden - Garden Cafe & Tea, Philo Garden Cafe", 21.0577438, 105.8326942, "Mo,Tu,We,Th,Fr,Sa,Su 07:30-23:00",
                "Philo Garden, cà phê sân vườn, quán cà phê nhiều cây, Từ Hoa, Tây Hồ, hồ Tây",
                "Quán cà phê sân vườn xanh ở Tây Hồ? Philo Garden",
                "Philo Garden ở 11 ngõ 5 phố Từ Hoa (Tây Hồ) có khuôn viên nhiều cây, bàn ghế đặt xen khoảng vườn và những góc riêng tư — hợp để thư giãn giữa phố. Đẹp nhất vào sáng sớm hoặc cuối chiều, nhất là mùa thu. Mở 7h30–23h.",
                "Philo Garden, garden cafe, leafy cafe, Tu Hoa, Tay Ho, West Lake",
                "Is there a green garden cafe in Tay Ho? Philo Garden",
                "Philo Garden at 11, lane 5 Từ Hoa (Tây Hồ) has tree-filled grounds with tables tucked among the garden and private corners — a calm escape in the city. Best early morning or late afternoon, especially in autumn. Open 7:30–23:00."),
            new("Tín Cà phê", "32 Đỗ Xuân Hợp", "https://vnexpress.net/8-quan-ca-phe-san-vuon-de-tan-huong-thu-ha-noi-5125038.html", "Tin Coffee", 21.0206632, 105.7619526, "Mo,Tu,We,Th,Fr,Sa,Su 08:00-22:00",
                "Tín Cà phê, cà phê sân vườn, hồ cá, phòng kính, matcha, Đỗ Xuân Hợp, Từ Liêm",
                "Quán cà phê sân vườn nhiều cây ở Từ Liêm? Tín Cà phê",
                "Tín Cà phê ở 32 Đỗ Xuân Hợp chia thành nhiều khu: sân vườn ngoài trời, hồ cá, phòng kính; cây cối phong phú như một ốc đảo thu nhỏ. Có cà phê, trà, matcha, nước ép và bánh nhẹ như biscotti, croissant. Mở 8h–22h.",
                "Tin Coffee, garden cafe, koi pond, glasshouse, matcha, Do Xuan Hop, Tu Liem",
                "Is there a leafy garden cafe in Tu Liem? Tin Coffee",
                "Tín Cà phê at 32 Đỗ Xuân Hợp has several areas — an outdoor garden, a fish pond and a glasshouse — with lush plants like a small oasis. It serves coffee, tea, matcha, juices and light bakes such as biscotti and croissants. Open 8:00–22:00."),
            new("Hai Tâm Hồn Coffee", "96 Mai Anh Tuấn", "https://vnexpress.net/8-quan-ca-phe-san-vuon-de-tan-huong-thu-ha-noi-5125038.html", "Quán cà phê Hai Tâm Hồn", 21.0191108, 105.8212891, "Mo,Tu,We,Th,Sa,Su 07:30-22:00; Fr 00:00-22:00",
                "Hai Tâm Hồn Coffee, cà phê view hồ, hồ Hoàng Cầu, Mai Anh Tuấn, Ô Chợ Dừa, Đống Đa",
                "Quán cà phê nhìn ra hồ Hoàng Cầu? Hai Tâm Hồn Coffee",
                "Hai Tâm Hồn Coffee ở 96 Mai Anh Tuấn có không gian tối giản, nhiều cây xanh và góc ngồi thoải mái; quán không rộng nhưng nhìn thẳng ra hồ Hoàng Cầu. Thực đơn có cà phê, trà và đồ uống thanh mát.",
                "Hai Tam Hon Coffee, lake-view cafe, Hoang Cau Lake, Mai Anh Tuan, Dong Da",
                "Is there a cafe overlooking Hoang Cau Lake? Hai Tam Hon Coffee",
                "Hai Tâm Hồn Coffee at 96 Mai Anh Tuấn is minimalist, with plants and comfortable seating; it isn't large but looks straight out over Hoàng Cầu Lake. The menu has coffee, tea and refreshing drinks."),
            new("L’étage", "9A Hàng Khay", "https://nhipsonghanoi.hanoimoi.vn/nhip-dap-ca-phe-ngo-pho-ha-noi-692146.html", "L'etage Cafe, Letage", 21.0255073, 105.8527225, "Mo,Tu,We,Th,Fr,Sa,Su 11:00-23:00",
                "L’étage, cà phê trứng, view Hồ Gươm, quán cà phê trên gác, Hàng Khay, Hoàn Kiếm",
                "Quán cà phê nhìn thẳng xuống Hồ Gươm? L’étage",
                "L’étage ở ngõ 9A Hàng Khay nhìn thẳng xuống Hồ Gươm; phải đi vào ngõ nhỏ và lên cầu thang tầng 2. Quán mở từ năm 2009 trong căn nhà gia đình anh Nguyễn Đức Cường sống suốt 3 thế hệ; tên tiếng Pháp nghĩa là \"tầng lầu\". Món bán chạy nhất là cà phê trứng. Mở 11h–23h.",
                "L'etage, egg coffee, Hoan Kiem Lake view, upstairs cafe, Hang Khay, Hoan Kiem",
                "Is there a cafe looking straight down onto Hoan Kiem Lake? L'etage",
                "L’étage, in alley 9A Hàng Khay, looks straight down onto Hoàn Kiếm Lake; you reach it through a narrow alley and up the stairs to the second floor. It opened in 2009 in the house where owner Nguyễn Đức Cường's family has lived for three generations; the French name means 'the floor'. Egg coffee is the best-seller. Open 11:00–23:00."),
            new("Cà Bóp", "30 Thuốc Bắc", "https://vnexpress.net/nhung-quan-ca-phe-mo-xuyen-tet-binh-ngo-5040160.html", "Cà Bóp - Eggcoffee & Art Corner", 21.0359857, 105.8483191, "Mo,Tu,We,Th,Fr,Sa,Su 07:00-22:30",
                "Cà Bóp, cà phê trứng, cà phê mía, cold brew, Thuốc Bắc, Hàng Vải, phố cổ",
                "Uống cà phê trứng trong không gian nhà phố cổ? Cà Bóp",
                "Cà Bóp ở 30 Thuốc Bắc (có cơ sở ở 23 Hàng Vải) giống một căn nhà phố cổ Hà Nội, là điểm hẹn của giới nhiếp ảnh, người trẻ và du khách nước ngoài; dịp Tết quán mở cửa và tổ chức gói, nấu bánh chưng. Thực đơn có cà phê trứng, cà phê mía, pha máy, cold brew, trà hoa cúc, trà đào cam sả. Mở 7h–22h30.",
                "Ca Bop, egg coffee, sugarcane coffee, cold brew, Thuoc Bac, Hang Vai, Old Quarter",
                "Where can I drink egg coffee in an Old Quarter house? Ca Bop",
                "Cà Bóp at 30 Thuốc Bắc (with another branch at 23 Hàng Vải) feels like an Old Quarter home and is a meeting spot for photographers, young locals and foreign visitors; at Tết it stays open and hosts bánh chưng wrapping and cooking. The menu has egg coffee, sugarcane coffee, espresso drinks, cold brew, chrysanthemum tea and peach-lemongrass tea. Open 7:00–22:30."),
            new("Phở Sướng", "24 ngõ Trung Yên", "https://vietnamnet.vn/quan-pho-suong-3-doi-o-pho-co-ha-noi-khien-vua-dau-bep-nho-mon-an-me-nau-2195485.html", null, 21.0334599, 105.8521462, "Mo 05:30-12:00,17:00-21:00; Tu,We,Th,Fr 05:30-12:00,17:00-21:30; Sa,Su 05:00-12:00,17:00-21:30",
                "Phở Sướng, phở bò, phở gia truyền, ngõ Trung Yên, Đinh Liệt, phố cổ, ăn sáng",
                "Quán phở gia truyền trong ngõ Trung Yên? Phở Sướng",
                "Phở Sướng ở 24 ngõ Trung Yên — con ngõ ẩm thực nổi tiếng của phố cổ — có mặt ở Hà Nội từ những năm 1930. Người đứng bếp chính hiện nay, chị Nguyễn Tuyết Lan, là thế hệ thứ ba; con cháu gia đình có ba cơ sở phở Sướng, cơ sở Trung Yên vẫn đông khách nhất. Quán bán sáng và tối.",
                "Pho Suong, beef pho, family pho, Trung Yen alley, Dinh Liet, Old Quarter, breakfast",
                "Is there a family-run pho in Trung Yen alley? Pho Suong",
                "Phở Sướng at 24 Trung Yên alley — the Old Quarter's best-known food lane — has been in Hanoi since the 1930s. The head cook today, Ms Nguyễn Tuyết Lan, is the third generation; the family runs three Phở Sướng shops, and the Trung Yên one is still the busiest. Open mornings and evenings."),
            new("Phở Ông Vui", "25 Hàng Giầy", "https://hanoimoi.vn/cong-bo-danh-sach-46-dia-chi-am-thuc-dat-chuan-tai-quan-hoan-kiem-688874.html", "Phở Vui, Phở Ông Vui Hàng Giầy", 21.035243, 105.8512159, "Mo,Tu,We,Th,Fr,Sa,Su 06:00-01:00",
                "Phở Ông Vui, phở Vui, phở bò, phở sốt vang, gân bò, Hàng Giầy, phố cổ, ăn đêm",
                "Ăn phở bò nước béo, đậm ở phố cổ? Phở Ông Vui",
                "Phở Ông Vui ở 25 Hàng Giầy đã hơn 30 năm, tên quán có từ đời bố mẹ chủ quán hiện nay, chị Vũ Thị Thuận. Quán có đủ tái, chín, tái nạm, tái gầu, sốt vang, thêm bắp bò, gân bò trần; nước phở béo và đậm hơn kiểu thanh nhẹ thường thấy ở Hà Nội. Mở từ sáng sớm tới khuya.",
                "Pho Ong Vui, Pho Vui, beef pho, beef stew pho, beef tendon, Hang Giay, Old Quarter, late night",
                "Where can I eat rich beef pho in the Old Quarter? Pho Ong Vui",
                "Phở Ông Vui at 25 Hàng Giầy has run for over 30 years, under a name from the parents of today's owner, Ms Vũ Thị Thuận. It serves rare, well-done, flank, brisket and wine-stewed beef pho, plus shank and blanched tendon; the broth is richer and fattier than Hanoi's usual light style. Open from early morning until late at night."),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var p in Places)
            {
                var topic = $"{p.Name} – {p.Address}";
                Insert(migrationBuilder, p, topic, "vi", p.QuestionVi, p.AnswerVi, p.KeywordsVi);
                Insert(migrationBuilder, p, topic, "en", p.QuestionEn, p.AnswerEn, p.KeywordsEn);
            }

            migrationBuilder.Sql("""
                UPDATE hanoi_knowledge SET answer = replace(answer, 'mèn mén, rượu ngô', 'mèn mén (bột ngô đồ), rượu ngô')
                WHERE category = 'food' AND language = 'vi' AND topic = 'A Bản Mountain Dew – 76 Trần Phú';
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var topics = string.Join(", ", Places.Select(p => Q($"{p.Name} – {p.Address}")));
            migrationBuilder.Sql($"DELETE FROM hanoi_knowledge WHERE category = 'food' AND topic IN ({topics});");
            migrationBuilder.Sql("""
                UPDATE hanoi_knowledge SET answer = replace(answer, 'mèn mén (bột ngô đồ), rượu ngô', 'mèn mén, rượu ngô')
                WHERE category = 'food' AND language = 'vi' AND topic = 'A Bản Mountain Dew – 76 Trần Phú';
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
