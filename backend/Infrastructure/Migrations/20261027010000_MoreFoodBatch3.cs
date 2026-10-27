using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Đợt 3 quán ăn (10/2026): +9 quán — phở gà (Bib Gourmand 2026), phở bò, bún riêu, bún ốc nguội, nộm,
    /// hoa quả dầm, cà phê khu Hai Bà Trưng / Đống Đa / phố cổ. Cùng quy trình MoreFoodBatch2: MiniMax tìm, Claude soát
    /// đoạn trích nguyên văn trên báo + Google Maps (đang mở, đúng số nhà, đúng tên). Loại: phở gà Quốc Vượng (Maps: đóng
    /// vĩnh viễn), Thiểu Số Trà & Cà Phê (tạm đóng), bánh cuốn Kim Liên (không có trên Maps). Nộm Thúy Béo: báo ghi số 3,
    /// Maps ghi số 7 ⇒ chỉ ghi tên phố. Toạ độ + giờ từ Google Maps 27/10/2026.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261027010000_MoreFoodBatch3")]
    public partial class MoreFoodBatch3 : Migration
    {
        private sealed record Place(string Name, string Address, string Source, string Aliases,
            double Lat, double Lon, string Hours,
            string KeywordsVi, string QuestionVi, string AnswerVi,
            string KeywordsEn, string QuestionEn, string AnswerEn);

        private static readonly Place[] Places =
        {
            new("Phở gà Hà", "15 Hàng Hòm", "https://vietnamnet.vn/quan-pho-ga-ha-noi-gia-nao-cung-ban-khach-dong-kin-vua-lot-danh-sach-michelin-2523809.html", "Phở Hà Hàng Hòm, Phở gà Hàng Hòm", 21.0319751, 105.8488074, "Mo,Tu,We,Th,Fr,Sa,Su 06:00-23:30",
                "Phở gà Hà, phở gà, phở gà trộn, xôi gà, Michelin, Bib Gourmand, Hàng Hòm, phố cổ, ăn đêm",
                "Ăn phở gà ở đâu? Phở gà Hà",
                "Phở gà Hà ở 15 Hàng Hòm là một trong 11 quán mới ở Việt Nam được Michelin xếp hạng Bib Gourmand năm 2026. Bà Hà mở quán từ năm 2008, khi còn bán tối trên vỉa hè Hàng Hòm. Quán có phở gà nước, phở gà trộn, miến gà, xôi gà, nộm gà bắp cải; bán từ sáng tới khuya, đông nhất khoảng 11h30–13h và 18h30–20h. Xôi gà bán rất chạy vào mùa đông.",
                "Pho Ga Ha, chicken pho, mixed chicken pho, sticky rice with chicken, Michelin, Bib Gourmand, Hang Hom, Old Quarter, late night",
                "Where can I eat chicken pho? Pho Ga Ha",
                "Phở gà Hà at 15 Hàng Hòm is one of 11 new places in Vietnam awarded Michelin Bib Gourmand in 2026. Mrs Hà opened it in 2008 as an evening stall on the Hàng Hòm pavement. It serves chicken pho in broth, dry mixed chicken pho, glass noodles with chicken, sticky rice with chicken and chicken-cabbage salad, from morning until late; busiest around 11:30–13:00 and 18:30–20:00. The sticky rice sells fast in winter."),
            new("Phở Biên", "1 Lê Văn Hưu", "https://vietnamnet.vn/quan-an-giai-ngay-mo-cua-xuyen-tet-o-ha-noi-co-noi-khong-phu-thu-2366978.html", null, 21.0181729, 105.8549774, "Mo,Tu,We,Th,Fr,Sa,Su 07:00-22:00",
                "Phở Biên, phở bò, phở sốt vang, ăn đêm, Lê Văn Hưu, Hai Bà Trưng",
                "Ăn phở bò buổi tối ở đâu? Phở Biên",
                "Phở Biên ở số 1 Lê Văn Hưu là một địa điểm ăn đêm có tiếng ở Hà Nội. Quán có phở tái, chín, nạm, gầu và sốt vang; nước dùng trong, thơm, không nồng gia vị hay mùi mắm.",
                "Pho Bien, beef pho, pho with beef stew, late night, Le Van Huu, Hai Ba Trung",
                "Where can I eat beef pho in the evening? Pho Bien",
                "Phở Biên at 1 Lê Văn Hưu is a well-known late-night spot in Hanoi. It serves pho with rare beef, well-done beef, flank, brisket and beef stew in wine sauce; the broth is clear and fragrant, not heavy on spices or fish sauce."),
            new("Bún riêu anh Tôm", "ngõ 25 Trần Xuân Soạn", "https://vietnamnet.vn/nhung-quan-an-giai-ngay-dip-dau-nam-o-ha-noi-co-quan-mo-xuyen-tet-2490943.html", null, 21.0169958, 105.8548063, "Mo,Tu,We,Th,Fr,Sa,Su 06:00-13:30",
                "Bún riêu anh Tôm, bún riêu, bún riêu cua, Trần Xuân Soạn, Hai Bà Trưng, ăn sáng",
                "Ăn bún riêu ở đâu? Bún riêu anh Tôm",
                "Bún riêu anh Tôm ở ngõ 25 Trần Xuân Soạn là hàng bún riêu quen thuộc của nhiều người Hà Nội. Nước dùng đậm đà, dậy vị thơm béo của gạch cua, thêm chút chua dịu của giấm bỗng. Quán bán từ sáng tới đầu giờ chiều.",
                "Bun Rieu Anh Tom, crab noodle soup, bun rieu, Tran Xuan Soan, Hai Ba Trung, breakfast",
                "Where can I eat crab noodle soup (bún riêu)? Bun Rieu Anh Tom",
                "Bún riêu anh Tôm in alley 25 Trần Xuân Soạn is a crab noodle soup shop many Hanoians know well. The broth is rich with the aroma of crab roe and a gentle sourness from fermented rice vinegar. Open from morning to early afternoon."),
            new("Nộm Thúy Béo", "Ngô Thì Nhậm", "https://vietnamnet.vn/nhung-quan-an-giai-ngay-dip-dau-nam-o-ha-noi-co-quan-mo-xuyen-tet-2490943.html", "Nộm Thuý Béo", 21.0185564, 105.8531203, "Mo,Tu,We,Th,Fr,Sa,Su 14:00-20:00",
                "Nộm Thúy Béo, nộm bò, nộm thập cẩm, bánh bột lọc, nem cuốn, ăn vặt, Ngô Thì Nhậm, Hàm Long, Hai Bà Trưng",
                "Ăn nộm bò ở đâu? Nộm Thúy Béo",
                "Nộm Thúy Béo ở phố Ngô Thì Nhậm, gần nhà thờ Hàm Long, bán nộm bò, nộm thập cẩm, bánh bột lọc và nem cuốn. Quán bán buổi chiều, hợp để ăn vặt giải ngán.",
                "Nom Thuy Beo, beef salad, green papaya salad, mixed salad, tapioca dumplings, fresh rolls, snacks, Ngo Thi Nham, Ham Long, Hai Ba Trung",
                "Where can I eat Hanoi beef salad (nộm bò)? Nom Thuy Beo",
                "Nộm Thúy Béo on Ngô Thì Nhậm street, near Hàm Long church, serves beef salad, mixed salad, tapioca dumplings (bánh bột lọc) and fresh rolls. It opens in the afternoon — a good light snack stop."),
            new("Phở gà Hạnh", "65B Lãn Ông", "https://vnexpress.net/cac-mon-bun-pho-cho-chuyen-du-xuan-ha-noi-4845615.html", "Phở Hạnh Lãn Ông, Phở trộn Lãn Ông", 21.0353248, 105.8484821, "Mo,Tu,We,Th,Fr,Sa,Su 17:30-23:00",
                "Phở gà Hạnh, phở gà trộn, phở trộn, phở gà, bún thang, Lãn Ông, phố cổ, ăn đêm, ăn tối",
                "Ăn phở gà trộn ở đâu? Phở gà Hạnh",
                "Phở gà Hạnh ở 65B Lãn Ông mở từ năm 1999, nổi tiếng với phở gà trộn: thịt gà, lạc rang, mỡ hành, xì dầu, rau húng, rau thơm. Quán còn có nộm gà bắp cải, xôi gà, bún thang. Quán chỉ bán buổi tối và hay hết hàng sớm.",
                "Pho Ga Hanh, mixed chicken pho, dry pho, chicken pho, bun thang, Lan Ong, Old Quarter, late night, dinner",
                "Where can I eat dry mixed chicken pho? Pho Ga Hanh",
                "Phở gà Hạnh at 65B Lãn Ông has been open since 1999 and is known for dry mixed chicken pho: chicken, roasted peanuts, scallion oil, soy sauce and fresh herbs. It also serves chicken-cabbage salad, sticky rice with chicken and bún thang. Evenings only, and it often sells out early."),
            new("Phở & Lẩu bò Tuấn Râu", "643 Đê La Thành", "https://vietnamnet.vn/nhung-quan-an-giai-ngay-dip-dau-nam-o-ha-noi-co-quan-mo-xuyen-tet-2490943.html", "Quán Tuấn Râu, Phở Tuấn Râu", 21.0238086, 105.814835, "Mo,Tu,We,Th,Fr,Sa,Su 00:00-24:00",
                "Phở & Lẩu bò Tuấn Râu, phở bò, lẩu bò, ăn đêm, Đê La Thành, Giảng Võ",
                "Ăn phở bò, lẩu bò ở Đê La Thành? Phở & Lẩu bò Tuấn Râu",
                "Phở & Lẩu bò Tuấn Râu ở 643 Đê La Thành chuyên các món từ thịt bò, phổ biến nhất là phở. Tô phở đầy đặn, nước dùng ngọt thanh tự nhiên, thịt bò mềm, đượm vị.",
                "Pho & Lau Bo Tuan Rau, beef pho, beef hotpot, late night, De La Thanh, Giang Vo",
                "Where can I eat beef pho or beef hotpot on De La Thanh? Pho & Lau Bo Tuan Rau",
                "Phở & Lẩu bò Tuấn Râu at 643 Đê La Thành specialises in beef dishes, pho above all. Bowls are generous, the broth naturally sweet and light, and the beef tender and flavourful."),
            new("Bún ốc nguội Tây Sơn", "ngõ 136 Tây Sơn", "https://vietnamnet.vn/5-quan-an-ngon-gia-phai-chang-khach-nen-thu-o-phuong-dong-da-ha-noi-2550427.html", "Bún ốc nguội bà Báu", 21.0121484, 105.8254562, "Mo,Tu,We,Th,Fr,Sa,Su 08:00-18:00",
                "Bún ốc nguội Tây Sơn, bún ốc nguội, bún ốc, ốc, Tây Sơn, Đống Đa",
                "Ăn bún ốc nguội ở đâu? Bún ốc nguội Tây Sơn",
                "Quán bún ốc nguội trong ngõ 136 Tây Sơn của chị em bà Báu và bà Thu Hường đã hút khách nhiều năm. Ốc vặn và ốc mít lấy từ vùng Phủ Lý (Hà Nam cũ), làm sạch, bỏ đuôi nên giòn sần sật, không tanh. Bát canh ốc màu vàng cam, chua nhẹ, ngọt thanh; quán không cho cà chua, hành lá hay rau sống.",
                "Bun Oc Nguoi Tay Son, cold snail noodles, bun oc, snails, Tay Son, Dong Da",
                "Where can I eat cold snail noodles (bún ốc nguội)? Bun Oc Nguoi Tay Son",
                "The cold snail noodle shop in alley 136 Tây Sơn, run by sisters Mrs Báu and Mrs Thu Hường, has drawn crowds for years. It uses two kinds of river snail — ốc vặn and the bigger ốc mít — from the Phủ Lý area (former Hà Nam province), cleaned and trimmed so they are crunchy with no fishy taste. The snail broth is orange-gold, lightly sour and gently sweet; no tomato, scallions or fresh greens are served."),
            new("Mono Coffee", "3 Nguyễn Huy Tự", "https://vnexpress.net/8-quan-ca-phe-san-vuon-de-tan-huong-thu-ha-noi-5125038.html", "MONO Coffee Lab", 21.0138978, 105.8625498, "Mo,Tu,We,Th,Fr,Sa,Su 07:30-22:30",
                "Mono Coffee, cà phê, quán cà phê yên tĩnh, sân vườn, tối giản, Nguyễn Huy Tự, Hai Bà Trưng",
                "Quán cà phê yên tĩnh có sân vườn? Mono Coffee",
                "Mono Coffee ở 3 Nguyễn Huy Tự theo phong cách tối giản: gam màu trung tính, nội thất ít chi tiết, ánh sáng dịu, hợp với ai muốn tìm khoảng lặng. Cơ sở này có sân vườn xanh rộng; thực đơn tập trung vào cà phê và đồ uống quen thuộc.",
                "Mono Coffee, coffee, quiet cafe, garden cafe, minimalist, Nguyen Huy Tu, Hai Ba Trung",
                "Is there a quiet cafe with a garden? Mono Coffee",
                "Mono Coffee at 3 Nguyễn Huy Tự is minimalist — neutral tones, simple furniture and soft light — good for a quiet break. This branch has a spacious green garden; the menu focuses on coffee and familiar drinks."),
            new("Hoa quả dầm 3 chị em", "ngõ 25 Thái Phiên", "https://vietnamnet.vn/top-5-quan-an-vat-ngon-re-o-ha-noi-khach-kien-nhan-cho-mua-2372928.html", "Xoài, Cóc & Ổi Dầm, Hàng hoa quả dầm 3 chị em", 21.0104902, 105.8501651, "Mo,Tu,We,Th,Fr,Sa,Su 09:00-20:30",
                "Hoa quả dầm 3 chị em, hoa quả dầm, xoài dầm, cóc dầm, ổi dầm, ăn vặt, Thái Phiên, Hai Bà Trưng",
                "Ăn xoài dầm, cóc dầm ở đâu? Hoa quả dầm 3 chị em",
                "Hàng hoa quả dầm của ba chị em bà Vũ Thị Loan ở đầu ngõ 25 phố Thái Phiên đã bán hơn 20 năm, khách gọi là hàng hoa quả dầm rẻ nhất Hà Nội. Ba chị em tự dầm theo công thức riêng, chọn quả tươi, không quá chín để vẫn giòn. Ngoài xoài, cóc, ổi còn có quả theo mùa như dứa, đào, mận, sấu.",
                "Hoa Qua Dam 3 Chi Em, smashed fruit, mango, ambarella, guava, street snack, Thai Phien, Hai Ba Trung",
                "Where can I try Hanoi's smashed sour fruit snack? Hoa Qua Dam 3 Chi Em",
                "The fruit stall of three sisters led by Mrs Vũ Thị Loan, at the head of alley 25 Thái Phiên, has been selling for over 20 years and is called the cheapest smashed-fruit stall in Hanoi. They season the fruit to their own recipe and pick fresh, not over-ripe fruit so it stays crunchy. Besides mango, ambarella and guava there are seasonal pineapple, peach, plum and sấu."),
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
