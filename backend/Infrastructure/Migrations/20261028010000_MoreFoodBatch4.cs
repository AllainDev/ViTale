using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Đợt 4 quán ăn (10/2026): +16 quán — Michelin Hà Nội (Mammom, ZAO, Huyền Hương, Phở 10 Lý Quốc Sư, Bếp Prime,
    /// Ngon Garden, Cồ Đàm, A Bản), nhà hàng chay (La Vegarie, Vị Lai), Senté, bánh trôi tàu Phạm Bằng, bánh cuốn ông Tới,
    /// phở Mạnh Cường, ăn đêm (Phở Thật, cháo cá Đoan Xồm). Cùng quy trình MoreFoodBatch3. Loại: Màu Gastro, bánh mì xúc xích
    /// đỏ (không có trên Maps), Chả cá Thăng Long 6B Đường Thành, Phở Thìn 61 Đinh Tiên Hoàng, Xôi cô Mây, phở 48 Hàng Đồng
    /// (Maps khác địa chỉ / khác tên); nhà hàng chay "Nàng Tấm" (trùng tên nhân vật chatbot). Cháo cá Đoan Xồm: báo ghi 213,
    /// Maps ghi 209 ⇒ chỉ ghi tên phố. Toạ độ + giờ từ Google Maps 28/10/2026.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261028010000_MoreFoodBatch4")]
    public partial class MoreFoodBatch4 : Migration
    {
        private sealed record Place(string Name, string Address, string Source, string Aliases,
            double Lat, double Lon, string Hours,
            string KeywordsVi, string QuestionVi, string AnswerVi,
            string KeywordsEn, string QuestionEn, string AnswerEn);

        private static readonly Place[] Places =
        {
            new("Mammom", "23 Phan Đình Phùng", "https://vnexpress.net/11-hang-quan-moi-vao-danh-sach-michelin-ngon-gia-phai-chang-5081875.html", "Nhà hàng Mammom, MAMMOM restaurant", 21.040046, 105.844824, null,
                "Mammom, nhà hàng Việt, món Việt ba miền, cơm nhà, Michelin, Bib Gourmand, múa rối nước, Phan Đình Phùng, Ba Đình, nhóm đông",
                "Nhà hàng món Việt ba miền cho nhóm đông? Mammom",
                "Mammom ở 23 Phan Đình Phùng là nhà hàng món Việt ba miền với gần 100 món theo mùa; tên gọi lấy cảm hứng từ hình ảnh người mẹ và mâm cơm nhà. Mở tháng 6/2024, nhà hàng được Michelin Guide 2026 trao Bib Gourmand (món ngon, giá hợp lý). Nhà hàng 6 tầng, phục vụ tới khoảng 300 khách cùng lúc, có combo, gọi món và set menu, cùng sân khấu múa rối nước. Món gợi ý: nem cua bể, sườn heo khìa mắm tỏi, mực hấp sốt mắm ngò, gỏi bò trộn cà pháo. Mở trưa 11h–14h và tối 17h30–22h.",
                "Mammom, Vietnamese restaurant, regional Vietnamese food, home-style, Michelin, Bib Gourmand, water puppetry, Phan Dinh Phung, Ba Dinh, large groups",
                "Is there a Vietnamese restaurant for big groups with food from all regions? Mammom",
                "Mammom at 23 Phan Đình Phùng serves food from all three regions of Vietnam — nearly 100 seasonal dishes — and is named after the idea of a mother's home-cooked meal. Opened in June 2024, it received a Michelin Bib Gourmand in the 2026 guide (good food at a fair price). The six-floor restaurant seats about 300 at once and offers combos, à la carte and set menus, plus a water-puppet stage. Try the sea-crab spring rolls, pork ribs braised with garlic fish sauce, squid steamed with coriander sauce and beef salad with pickled eggplant. Open 11:00–14:00 and 17:30–22:00."),
            new("Phở gà Huyền Hương", "20 Bảo Khánh", "https://vnexpress.net/9-hang-quan-moi-vao-danh-sach-michelin-tuyen-chon-5082148.html", "Huyền Hương Chicken Phở, Phở gà Báo Khánh", 21.0301347, 105.8504545, null,
                "Phở gà Huyền Hương, phở gà, phở bò, Michelin Selected, Bảo Khánh, Hồ Gươm, phố cổ, ăn sáng",
                "Quán phở gà gần Hồ Gươm có Michelin? Phở gà Huyền Hương",
                "Phở gà Huyền Hương ở 20 Bảo Khánh, sát hồ Hoàn Kiếm, là một trong 9 quán mới vào danh sách Michelin Selected năm 2026. Quán chuyên phở gà nước dùng béo ngậy, đậm đà, có cả phở bò; suất ăn đầy đặn, quán 3 tầng có phòng riêng cho khách đặt trước. Bát đặc biệt có thịt gà, trứng non, gan, mề, tiết, mọc. Quán mở 6h–21h, đông nhất giờ ăn sáng và trưa; không gian nhỏ nên giờ cao điểm hay phải chờ.",
                "Pho Ga Huyen Huong, chicken pho, beef pho, Michelin Selected, Bao Khanh, Hoan Kiem Lake, Old Quarter, breakfast",
                "Is there a Michelin-listed chicken pho near Hoan Kiem Lake? Pho Ga Huyen Huong",
                "Phở gà Huyền Hương at 20 Bảo Khánh, right by Hoàn Kiếm Lake, is one of 9 new places on the Michelin Selected list in 2026. It specialises in chicken pho with a rich, savoury broth and also serves beef pho; portions are generous and the three-floor shop has private rooms for bookings. The special bowl comes with chicken, young eggs, liver, gizzard, blood cake and chicken paste. Open 6:00–21:00, busiest at breakfast and lunch; it is small, so expect a wait at peak times."),
            new("Cồ Đàm", "68 Trần Hưng Đạo", "https://vnexpress.net/5-nha-hang-chay-voi-phong-cach-khac-biet-cho-mua-vu-lan-o-ha-noi-5111132.html", "Cồ Đàm Chay, Nhà hàng chay Cồ Đàm", 21.0225387, 105.8476494, "Mo,Tu,We,Th,Fr,Sa,Su 11:00-13:30,18:00-20:30",
                "Cồ Đàm, nhà hàng chay, chay fine dining, đồ chay, Michelin, Phật giáo, Champa, Trần Hưng Đạo, Hoàn Kiếm",
                "Nhà hàng chay sang trọng ở Hà Nội? Cồ Đàm",
                "Cồ Đàm ở 68 Trần Hưng Đạo phục vụ món chay Việt theo phong cách fine dining, lấy cảm hứng từ Phật giáo và văn hóa Champa, dùng rau củ theo mùa; đây là nhà hàng chay duy nhất ở Hà Nội có tên trong Michelin Guide. Thực đơn có bánh mãn Đà La, phở cuốn nhân nấm, hoa chiên bí giòn, gỏi chiên Đàm, cuốn tịnh lạc, canh tả vọng, xôi dẻo diệu lạc. Không gian có cổng vòm gạch đất nung, hồ nước và tượng Phật. Mở trưa và tối.",
                "Co Dam, vegetarian restaurant, vegan fine dining, vegetarian, Michelin, Buddhist, Champa, Tran Hung Dao, Hoan Kiem",
                "Is there an upscale vegetarian restaurant in Hanoi? Co Dam",
                "Cồ Đàm at 68 Trần Hưng Đạo serves Vietnamese vegetarian food as fine dining, inspired by Buddhism and Champa culture and built on seasonal vegetables; it is the only vegetarian restaurant in Hanoi listed in the Michelin Guide. Dishes include mandala cake, pho rolls with mushrooms, crispy fried squash blossoms, vegetable rolls and sticky rice. The space has terracotta brick arches, a pond and Buddha statues. Open for lunch and dinner."),
            new("Ngon Garden", "70 Nguyễn Du", "https://vnexpress.net/7-quan-com-nha-michelin-khach-nen-thu-o-ha-noi-dip-2-9-4933031.html", "Nhà hàng Ngon Garden", 21.0197517, 105.845199, "Mo,Tu,We,Th,Fr,Sa,Su 06:30-22:00",
                "Ngon Garden, nhà hàng Việt, cơm mâm, cơm nhà, sân vườn, Michelin, hồ Thiền Quang, Nguyễn Du, Hai Bà Trưng, nhóm đông, gia đình",
                "Nhà hàng Việt có sân vườn cho gia đình? Ngon Garden",
                "Ngon Garden ở 70 Nguyễn Du, đối diện hồ Thiền Quang, là nhà hàng món Việt trên khu đất gần 3.000 m² phủ bóng cây, hơn 200 món; năm 2025 là lần thứ ba nhà hàng được Cẩm nang Michelin vinh danh. Món được yêu thích: cơm rang hải sản hoặc trứng cua, cơm mâm với cá lóc kho tộ, thịt ba chỉ rang cháy cạnh, tôm sú kho tộ, gà rang gừng — gợi nhớ bữa cơm nhà. Mở 6h30–22h.",
                "Ngon Garden, Vietnamese restaurant, family-style meal, home cooking, garden restaurant, Michelin, Thien Quang Lake, Nguyen Du, Hai Ba Trung, groups, family",
                "Is there a Vietnamese garden restaurant for families? Ngon Garden",
                "Ngon Garden at 70 Nguyễn Du, facing Thiền Quang Lake, is a Vietnamese restaurant on nearly 3,000 m² of tree-shaded grounds with over 200 dishes; in 2025 it was recognised by the Michelin Guide for the third time. Favourites include seafood or crab-roe fried rice and family-style trays of clay-pot fish, crispy pork belly, clay-pot prawns and ginger chicken — like a home-cooked meal. Open 6:30–22:00."),
            new("Phở 10 Lý Quốc Sư", "10 Lý Quốc Sư", "https://dantri.com.vn/du-lich/michelin-goi-ten-3-quan-pho-ha-noi-khach-tay-khen-khach-viet-thay-thuong-20250610212124136.htm", "Pho 10 Ly Quoc Su, Phở Lý Quốc Sư", 21.0304701, 105.84876, "Mo,Th 06:00-21:00; Tu,We,Fr,Sa,Su 06:00-21:45",
                "Phở 10 Lý Quốc Sư, phở bò, Michelin, Bib Gourmand, Lý Quốc Sư, Chân Cầm, phố cổ, điều hòa",
                "Quán phở bò Bib Gourmand ở phố cổ? Phở 10 Lý Quốc Sư",
                "Phở 10 Lý Quốc Sư ở góc phố Lý Quốc Sư – Chân Cầm đã ba năm liên tiếp (tính đến 2025) có tên trong danh sách Bib Gourmand của Michelin. Khác nhiều quán phở vỉa hè, quán gọn gàng, sạch sẽ, có điều hòa, sức chứa hơn 40 khách và thường kín chỗ. Mở từ sáng sớm tới tối.",
                "Pho 10 Ly Quoc Su, beef pho, Michelin, Bib Gourmand, Ly Quoc Su, Chan Cam, Old Quarter, air-conditioned",
                "Is there a Bib Gourmand beef pho in the Old Quarter? Pho 10 Ly Quoc Su",
                "Phở 10 Lý Quốc Sư, on the corner of Lý Quốc Sư and Chân Cầm streets, has been on Michelin's Bib Gourmand list three years running (as of 2025). Unlike many pavement pho stalls it is tidy, clean and air-conditioned, seats over 40 and is often full. Open from early morning to evening."),
            new("Senté", "20 Nguyễn Quang Bích", "https://vnexpress.net/10-nha-hang-cho-gia-dinh-ban-be-o-ha-noi-ngay-nghi-1-5-5066572.html", "Senté - The Flavour of Lotus, Sente", 21.0320329, 105.8456596, "Mo,Tu,We,Th,Fr,Sa,Su 10:30-14:00,17:30-22:00",
                "Senté, món hoa sen, củ sen, nhà hàng Việt, biệt thự Pháp, eat clean, Nguyễn Quang Bích, phố cổ",
                "Nhà hàng Việt trong biệt thự Pháp, món từ hoa sen? Senté",
                "Senté – The Flavour of Lotus ở 20 Nguyễn Quang Bích là nhà hàng Việt trong ngõ giữa phố cổ, không gian yên bình, nhiều cây xanh, kiến trúc biệt thự Pháp cổ. Món ăn xoay quanh hoa sen — từ hoa, lá, hạt đến củ — kết hợp truyền thống và hiện đại: gỏi tôm bưởi củ sen, củ sen chiên giòn, cơm gạo lứt hạt sen kèm thịt nướng. Hợp với bữa ăn nhẹ nhàng, eat clean.",
                "Sente, The Flavour of Lotus, lotus cuisine, lotus root, Vietnamese restaurant, French villa, clean eating, Nguyen Quang Bich, Old Quarter",
                "Is there a Vietnamese restaurant in a French villa that cooks with lotus? Sente",
                "Senté – The Flavour of Lotus at 20 Nguyễn Quang Bích is a Vietnamese restaurant down a lane in the Old Quarter, calm and leafy, in an old French villa. Its dishes revolve around the lotus — flower, leaf, seed and root — mixing tradition and modern style: prawn-pomelo-lotus-root salad, crispy lotus root, brown rice with lotus seeds and grilled pork. Good for a light, clean meal."),
            new("La Vegarie", "4 Tràng Thi", "https://vnexpress.net/5-nha-hang-chay-voi-phong-cach-khac-biet-cho-mua-vu-lan-o-ha-noi-5111132.html", null, 21.0265264, 105.849885, "Mo,Tu,We,Th,Fr,Sa,Su 11:00-14:30,18:00-22:00",
                "La Vegarie, nhà hàng chay, chay kiểu Âu, pizza chay, lasagna chay, Tràng Thi, Hoàn Kiếm",
                "Nhà hàng chay món Âu ở Hà Nội? La Vegarie",
                "La Vegarie ở 4 Tràng Thi khác phần lớn quán chay Hà Nội: thực đơn lấy cảm hứng từ ẩm thực Pháp, Italy, Ấn Độ, biến tấu bằng rau củ, nấm, các loại đậu — có lasagna, pizza, thịt bò chay (beetroot seitan), cà ri xanh với kebab khoai môn, gan ngỗng chay, pasta. Mở trưa và tối.",
                "La Vegarie, vegetarian restaurant, vegan Western food, vegan pizza, vegan lasagna, Trang Thi, Hoan Kiem",
                "Is there a Western-style vegetarian restaurant in Hanoi? La Vegarie",
                "La Vegarie at 4 Tràng Thi stands out from Hanoi's mostly Vietnamese vegetarian places: its menu draws on French, Italian and Indian cooking, remade with vegetables, mushrooms and beans — lasagna, pizza, beetroot seitan 'beef', green curry with taro kebab, vegan foie gras and pasta. Open for lunch and dinner."),
            new("Vị Lai", "177 Bùi Thị Xuân", "https://vietnamnet.vn/vi-lai-chay-nha-hang-am-thuc-thuan-nguyen-giua-long-ha-noi-2402890.html", "Vị Lai chay, Nhà hàng chay Vị Lai", 21.0122329, 105.8499576, "Mo 10:30-14:00,17:00-21:00; Tu,We 10:30-14:00,17:30-22:00; Th 10:30-22:00; Fr,Sa,Su 10:30-14:00,17:30-21:00",
                "Vị Lai, nhà hàng chay, chay Á Âu, ẩm thực thuần nguyên, Bùi Thị Xuân, Hai Bà Trưng",
                "Nhà hàng chay Á – Âu ở Hai Bà Trưng? Vị Lai",
                "Vị Lai ở 177 Bùi Thị Xuân phục vụ món chay từ năm 2018, theo triết lý “ẩm thực thuần nguyên”: nguyên liệu tươi sạch theo mùa, giữ vị nguyên bản, kết hợp chay Á – Âu. Món đặc sắc: bí ngô nướng kiểu Vị Lai, củ sen lắc phô mai, mỳ Morel. Mở trưa và tối.",
                "Vi Lai, vegetarian restaurant, Asian-European vegetarian, seasonal, Bui Thi Xuan, Hai Ba Trung",
                "Is there an Asian-European vegetarian restaurant in Hai Ba Trung? Vi Lai",
                "Vị Lai at 177 Bùi Thị Xuân has served vegetarian food since 2018 on a philosophy of pure, original cooking: fresh seasonal ingredients that keep their natural taste, blending Asian and European styles. Signatures include Vị Lai roasted pumpkin, lotus root tossed with cheese and morel noodles. Open for lunch and dinner."),
            new("Bánh trôi tàu Phạm Bằng", "30 Hàng Giầy", "https://vnexpress.net/nhung-quan-an-binh-dan-tren-30-nam-hut-khach-o-ha-noi-4929412.html", null, 21.0350958, 105.8511375, "Mo,Tu,We,Th,Fr,Sa,Su 15:30-22:00",
                "Bánh trôi tàu Phạm Bằng, bánh trôi tàu, chí mà phù, lục tàu xá, chè, Hàng Giầy, phố cổ, ăn chiều",
                "Ăn bánh trôi tàu ở đâu? Bánh trôi tàu Phạm Bằng",
                "Quán bánh trôi tàu của cố nghệ sĩ Phạm Bằng ở 30 Hàng Giầy đã hơn 30 năm tuổi; từng đóng cửa khoảng 5 năm, mở lại từ 2017 và nay do con ông quản lý. Ba món đặc trưng: chí mà phù, lục tàu xá và bánh trôi tàu. Dọc ngõ nhỏ, một bên là bếp, một bên là bàn cho khách. Hợp nhất vào buổi chiều tối.",
                "Banh Troi Tau Pham Bang, Chinese-style sweet dumplings, black sesame soup, mung bean soup, Hang Giay, Old Quarter, afternoon",
                "Where can I eat bánh trôi tàu (warm sweet dumplings)? Banh Troi Tau Pham Bang",
                "The sweet-dumpling shop of the late actor Phạm Bằng at 30 Hàng Giầy is over 30 years old; it closed for about five years, reopened in 2017 and is now run by his child. Its three signatures are black sesame soup (chí mà phù), mung bean soup (lục tàu xá) and warm ginger dumplings (bánh trôi tàu). In the narrow alley the kitchen is on one side and tables on the other. Best in the late afternoon and evening."),
            new("Cháo cá Đoan Xồm", "Hàng Bông", "https://ngoisao.vnexpress.net/quan-chao-ca-doan-xom-hang-bong-ban-xuyen-dem-30-nam-nup-trong-hem-o-pho-co-ha-noi-5134389.html", "Quán cháo cá Đoan Xồm", 21.0287768, 105.844448, "Mo,Tu,We,Th,Fr,Sa,Su 16:00-05:00",
                "Cháo cá Đoan Xồm, cháo cá, ăn đêm, Hàng Bông, phố cổ, mở khuya",
                "Ăn cháo cá đêm ở phố cổ? Cháo cá Đoan Xồm",
                "Cháo cá Đoan Xồm của gia đình anh Phạm Gia Long bán từ khoảng 1996–1997 trên phố Hàng Bông. Quán từng ở số 213 hơn 20 năm; sau dịch Covid-19 chuyển lên tầng hai trong một con hẻm nhỏ cùng phố. Quán bán từ chiều tối tới khoảng 5h sáng hôm sau — địa chỉ ăn đêm quen thuộc.",
                "Chao Ca Doan Xom, fish congee, late-night food, Hang Bong, Old Quarter, open late",
                "Where can I eat fish congee late at night in the Old Quarter? Chao Ca Doan Xom",
                "Cháo cá Đoan Xồm, run by Mr Phạm Gia Long's family, has sold fish congee on Hàng Bông street since about 1996–1997. It spent over 20 years at No. 213, then after Covid-19 moved upstairs in a small alley on the same street. Open from evening until about 5 a.m. — a well-known late-night stop."),
            new("Bánh cuốn ông Tới", "31 Hồng Phúc", "https://vietnamnet.vn/nhung-quan-an-giai-ngay-dip-dau-nam-o-ha-noi-co-quan-mo-xuyen-tet-2490943.html", null, 21.0414826, 105.8481449, "Mo,Tu,We,Th,Fr,Sa,Su 06:30-23:30",
                "Bánh cuốn ông Tới, bánh cuốn, bánh cuốn nóng, Hồng Phúc, Ba Đình, ăn sáng",
                "Ăn bánh cuốn nóng ở Ba Đình? Bánh cuốn ông Tới",
                "Bánh cuốn ông Tới, cơ sở ở 31 Hồng Phúc (Ba Đình), có bánh cuốn vỏ mỏng, mềm mịn, vừa dẻo vừa thơm, nhân thịt băm và mộc nhĩ xào đậm vị, không quá dầu mỡ. Quán bán từ sáng tới tối muộn.",
                "Banh Cuon Ong Toi, steamed rice rolls, banh cuon, Hong Phuc, Ba Dinh, breakfast",
                "Where can I eat steamed rice rolls in Ba Dinh? Banh Cuon Ong Toi",
                "Bánh cuốn ông Tới, at its 31 Hồng Phúc branch (Ba Đình), makes thin, silky, slightly chewy rice rolls filled with minced pork and well-seasoned wood-ear mushroom, not too oily. Open from morning until late evening."),
            new("ZAO", "4 Ngõ Huế", "https://vnexpress.net/9-hang-quan-moi-vao-danh-sach-michelin-tuyen-chon-5082148.html", "ZAO - Vietnamese Rooted Eatery, Zao", 21.0148247, 105.8529904, "Mo,Tu,We,Th,Fr,Sa,Su 18:00-23:00",
                "ZAO, nhà hàng Việt đương đại, Michelin Selected, bingsu cà chua, Ngõ Huế, Hai Bà Trưng, ăn tối",
                "Nhà hàng Việt đương đại mới vào Michelin? ZAO",
                "ZAO ở 4 Ngõ Huế là nhà hàng ẩm thực Việt đương đại, một trong 9 địa chỉ mới vào danh sách Michelin Selected năm 2026. Bếp trưởng gốc Hà Nội, từng làm việc ở nước ngoài, áp dụng tư duy ẩm thực toàn cầu vào nguyên liệu bản địa. Món gây chú ý: bingsu cà chua (cà chua bi, phô mai trâu, đá bào chanh húng quế), pate ốc móng tay, cá hồi ăn kèm rau mầm. Quán chỉ mở buổi tối.",
                "ZAO, modern Vietnamese restaurant, Michelin Selected, tomato bingsu, Ngo Hue, Hai Ba Trung, dinner",
                "Which new modern Vietnamese restaurant made the Michelin list? ZAO",
                "ZAO at 4 Ngõ Huế is a contemporary Vietnamese restaurant and one of 9 new places on the Michelin Selected list in 2026. Its Hanoi-born chef, who worked abroad, applies a global approach to local ingredients. Notable dishes: tomato bingsu (cherry tomato, buffalo mozzarella, lime-basil shaved ice), razor-clam pâté and salmon with microgreens. Dinner only."),
            new("A Bản Mountain Dew", "76 Trần Phú", "https://vnexpress.net/7-quan-com-nha-michelin-khach-nen-thu-o-ha-noi-dip-2-9-4933031.html", "A Bản, A Bản - Mountain Dew", 21.0325838, 105.8320913, "Mo,Tu,We,Th,Fr,Sa,Su 10:00-14:00,17:00-23:00",
                "A Bản Mountain Dew, món Tây Bắc, đặc sản vùng cao, xôi ngũ sắc, mèn mén, thịt nướng, Michelin, Trần Phú, Ba Đình",
                "Ăn món Tây Bắc ở Hà Nội? A Bản Mountain Dew",
                "A Bản Mountain Dew ở 76 Trần Phú (Ba Đình) chuyên món núi rừng Tây Bắc, có tên trong danh sách Michelin gợi ý (2025). Chủ nhà hàng là người Lạng Sơn, giới thiệu đặc sản vùng cao như các loại thịt nướng, xôi ngũ sắc, cùng món của người H'Mông: mèn mén, rượu ngô, lẩu với thịt và rau rừng. Mở trưa và tối.",
                "A Ban Mountain Dew, northwestern Vietnamese food, highland specialties, five-colour sticky rice, men men, grilled meat, Michelin, Tran Phu, Ba Dinh",
                "Where can I eat northwestern highland food in Hanoi? A Ban Mountain Dew",
                "A Bản Mountain Dew at 76 Trần Phú (Ba Đình) specialises in food from the northwestern mountains and was on the Michelin recommended list (2025). The owner, from Lạng Sơn, showcases highland specialities such as grilled meats and five-colour sticky rice, plus H'Mông dishes: mèn mén (steamed corn), corn liquor and hotpot with meat and forest greens. Open for lunch and dinner."),
            new("Bếp Prime", "12 Hàng Điếu", "https://vnexpress.net/10-nha-hang-cho-gia-dinh-ban-be-o-ha-noi-ngay-nghi-1-5-5066572.html", "Bếp Quán, Bep Prime", 21.0335102, 105.8468648, "Mo,Tu,We,Th,Fr,Sa,Su 10:00-14:30,17:30-23:00",
                "Bếp Prime, Bếp Quán, món Việt ba miền, nhà hàng hoài cổ, Michelin Selected, Hàng Điếu, phố cổ, nhóm đông, gia đình",
                "Nhà hàng món Việt không gian hoài cổ ở phố cổ? Bếp Prime",
                "Bếp Prime ở 12 Hàng Điếu thuộc chuỗi Bếp Quán (cơ sở đầu tiên trên phố Thợ Nhuộm) và đã nhận Michelin Selected ba năm liên tiếp (tính đến 2026). Không gian hoài cổ với bàn gỗ, đèn tre; thực đơn đa dạng món ăn ba miền Việt Nam. Mở trưa và tối.",
                "Bep Prime, Bep Quan, regional Vietnamese food, retro restaurant, Michelin Selected, Hang Dieu, Old Quarter, groups, family",
                "Is there a retro-style Vietnamese restaurant in the Old Quarter? Bep Prime",
                "Bếp Prime at 12 Hàng Điếu belongs to the Bếp Quán group (which started on Thợ Nhuộm street) and has been Michelin Selected three years running (as of 2026). The room is retro, with wooden tables and bamboo lamps, and the menu covers dishes from all three regions of Vietnam. Open for lunch and dinner."),
            new("Phở Mạnh Cường", "23 Hàng Muối", "https://vnexpress.net/cac-mon-bun-pho-cho-chuyen-du-xuan-ha-noi-4845615.html", null, 21.0339734, 105.8547932, "Mo,Tu,We,Th,Fr,Sa,Su 05:30-13:30,17:00-21:30",
                "Phở Mạnh Cường, phở bò, phở bao cấp, Hàng Muối, phố cổ, ăn sáng",
                "Ăn phở bò kiểu bao cấp ở phố cổ? Phở Mạnh Cường",
                "Phở Mạnh Cường ở 23 Hàng Muối chuyên các loại phở bò đặc trưng thời bao cấp ở Hà Nội: nước dùng béo, phần bắp, nạm, gầu bò thơm ngon. Phố Hàng Muối xưa là nơi tụ họp các nhà buôn muối bán sỉ. Quán bán sáng và tối.",
                "Pho Manh Cuong, beef pho, subsidy-era pho, Hang Muoi, Old Quarter, breakfast",
                "Where can I eat old-style beef pho in the Old Quarter? Pho Manh Cuong",
                "Phở Mạnh Cường at 23 Hàng Muối serves beef pho in the style of Hanoi's subsidy era: a rich broth with shank, flank and brisket. Hàng Muối was once the street of wholesale salt merchants. Open mornings and evenings."),
            new("Phở Thật", "48 Trần Nhật Duật", "https://vietnamnet.vn/8-quan-bun-pho-mo-ban-dem-ngon-dong-khach-o-phuong-hoan-kiem-2552787.html", null, 21.0381241, 105.8520641, "Mo off; Tu,We,Th,Fr,Sa,Su 18:00-05:00",
                "Phở Thật, phở bò, phở sốt vang, ăn đêm, mở khuya, Trần Nhật Duật, phố cổ",
                "Ăn phở đêm khuya ở phố cổ? Phở Thật",
                "Phở Thật ở 48 Trần Nhật Duật là quán ăn đêm nổi tiếng, mở từ khoảng 18h tới 4–5h sáng hôm sau. Ba món đắt hàng nhất: phở tái, phở chín, phở sốt vang; nồi sốt vang nấu từ thịt và nước sốt gia truyền, không cho cà rốt hay cà chua như nhiều hàng khác.",
                "Pho That, beef pho, pho with beef stew, late-night food, open late, Tran Nhat Duat, Old Quarter",
                "Where can I eat pho late at night in the Old Quarter? Pho That",
                "Phở Thật at 48 Trần Nhật Duật is a well-known late-night spot, open from about 18:00 until 4–5 a.m. Its three best-sellers are pho with rare beef, well-done beef and beef stewed in wine sauce; the stew uses a family recipe with no carrot or tomato, unlike many other shops."),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var p in Places)
            {
                var topic = $"{p.Name} – {p.Address}";
                Insert(migrationBuilder, p, topic, "vi", p.QuestionVi, p.AnswerVi, p.KeywordsVi);
                Insert(migrationBuilder, p, topic, "en", p.QuestionEn, p.AnswerEn, p.KeywordsEn);
            }
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var topics = string.Join(", ", Places.Select(p => Q($"{p.Name} – {p.Address}")));
            migrationBuilder.Sql($"DELETE FROM hanoi_knowledge WHERE category = 'food' AND topic IN ({topics});");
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
