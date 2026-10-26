using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Đợt 2 quán ăn (10/2026): +17 quán — gà tần, bún cá, phở cuốn, chè, ốc, buffet chay, món miền Tây,
    /// ngan cháy tỏi, nướng Hàn Quốc / món Nhật khu Mỹ Đình – Cầu Giấy. Cùng quy trình MoreFoodAndHours: MiniMax tìm,
    /// Claude soát đoạn trích nguyên văn trên báo + Google Maps (đang mở, đúng số nhà, ĐÚNG TÊN — 24A Nguyễn Thái Học
    /// nay là quán khác nên bún hải sản ở đó bị loại). Toạ độ + giờ từ Google Maps 26/10/2026.
    /// Đổi tên "Bún riêu Cửa Bắc" ⇒ "Bún riêu Mai Thư" (tên thật của quán, chủ là chị Mai Thư; giữ tên cũ làm alias).
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261026020000_MoreFoodBatch2")]
    public partial class MoreFoodBatch2 : Migration
    {
        private sealed record Place(string Name, string Address, string Source, string Aliases,
            double Lat, double Lon, string Hours,
            string KeywordsVi, string QuestionVi, string AnswerVi,
            string KeywordsEn, string QuestionEn, string AnswerEn);

        private static readonly Place[] Places =
        {
            new("Mì gà tần bà Liên", "24 Hàng Bồ", "https://vietnamnet.vn/quan-ga-tan-nup-trong-ngach-nho-pho-co-ha-noi-kho-tim-van-dong-kin-2559474.html", "Mỳ gà tần 24, Mì gà tần Hàng Bồ, Thùy Liên", 21.0340307, 105.8496598, "Mo,Tu,We,Th,Fr,Sa,Su 17:30-23:30",
                "Mì gà tần bà Liên, gà tần, mì gà tần, thuốc Bắc, Hàng Bồ, phố cổ, ăn tối",
                "Ăn gà tần ở đâu? Mì gà tần bà Liên",
                "Mì gà tần bà Liên ở 24 Hàng Bồ do bà Phạm Thùy Liên làm chủ; đầu năm 2026 quán chuyển vào căn nhà riêng rộng khoảng 47 m², từng là nơi sống của 4 thế hệ nhà chồng bà, phục vụ cùng lúc 50–60 khách. Gà tần nấu với ngải cứu và nước hầm thuốc Bắc 5 vị: kỷ tử, quy, táo đỏ, thục địa, ý dĩ. Quán bán buổi tối.",
                "Ba Lien chicken herbal soup, ga tan, chicken herbal noodle soup, Hang Bo, Old Quarter, dinner",
                "Where can I eat chicken herbal soup (gà tần)? Mi Ga Tan Ba Lien",
                "Mì gà tần bà Liên at 24 Hàng Bồ is run by Mrs Phạm Thùy Liên; in early 2026 it moved into her family home, about 47 m² and once home to four generations of her husband's family, seating 50–60 guests. The chicken is simmered with mugwort in a five-herb broth: goji, angelica, red dates, rehmannia and Job's tears. Open in the evening."),
            new("Bún cá Văn", "174 Quán Thánh", "https://vnexpress.net/quan-bun-ca-ha-noi-tung-len-kenh-truyen-hinh-my-4656819.html", null, 21.0428203, 105.8396311, "Mo,Tu,We,Th,Fr,Sa,Su 06:00-15:00",
                "Bún cá Văn, bún cá, bún cá Hà Nội, CNN, Quán Thánh, Ba Đình",
                "Ăn bún cá ở đâu ngon? Bún cá Văn",
                "Bún cá Văn ở 174 Quán Thánh của bà Nguyễn Thị Văn, mở từ năm 2010, từng được kênh CNN giới thiệu là một trong 5 món phải thử khi đến Hà Nội. Nước dùng ninh từ xương cá 3–4 tiếng, thêm bỗng rượu và sá sùng cho ngọt thanh, không tanh.",
                "Bun Ca Van, fish noodle soup, bun ca Hanoi, CNN, Quan Thanh, Ba Dinh",
                "Where can I eat good fish noodle soup? Bun Ca Van",
                "Bún cá Văn at 174 Quán Thánh, run by Mrs Nguyễn Thị Văn since 2010, was featured on CNN as one of five dishes to try in Hanoi. The broth is simmered from fish bones for 3–4 hours with fermented rice lees and dried sá sùng worms, giving a clean sweetness with no fishy taste."),
            new("Bún cá Sâm Cây Si", "ngõ Trung Yên", "https://vnexpress.net/nhung-quan-an-binh-dan-tren-30-nam-hut-khach-o-ha-noi-4929412.html", "Bún cá Cây Si, Bún cá Sâm", 21.0334206, 105.8525924, "Mo,Tu,We,Th,Fr,Sa,Su 07:00-17:00",
                "Bún cá Sâm Cây Si, bún cá, cá cuốn thịt, ngõ Trung Yên, phố cổ",
                "Quán bún cá lâu đời ở phố cổ? Bún cá Sâm Cây Si",
                "Bún cá Sâm Cây Si ở ngõ Trung Yên (phố cổ) đã bán 30 năm, nổi tiếng với món cá cuốn thịt bà Sâm làm theo công thức học từ Huế. Nước dùng chua thanh ninh từ xương cá với dứa và cà chua. Quán có khoảng 10 bàn ngoài ngõ và một gian nhỏ trong nhà.",
                "Bun Ca Sam Cay Si, fish noodle soup, fish-and-pork rolls, Trung Yen alley, Old Quarter",
                "Is there an old fish noodle shop in the Old Quarter? Bun Ca Sam Cay Si",
                "Bún cá Sâm Cây Si in Trung Yên alley (Old Quarter) has been selling for 30 years and is known for fish rolled with pork, made by Mrs Sâm to a recipe she learned in Huế. The light, tangy broth is simmered from fish bones with pineapple and tomato. There are about 10 tables in the alley plus a small room inside."),
            new("Bún cá Hạnh Béo", "30 Nguyễn Thái Học", "https://vietnamnet.vn/mon-an-ha-noi-khien-khach-tay-me-man-phai-goi-2-suat-cho-bo-them-2435916.html", null, 21.0293539, 105.8402791, "Mo,Tu,We,Th,Fr,Sa,Su 09:00-14:30",
                "Bún cá Hạnh Béo, bún cá chấm, bún cá, Nguyễn Thái Học, Ba Đình",
                "Ăn bún cá chấm ở đâu? Bún cá Hạnh Béo",
                "Bún cá Hạnh Béo ở 30 Nguyễn Thái Học là một trong những hàng bún cá chấm được báo giới thiệu ở Hà Nội, cùng bún cá chấm bà Tâm (80 Láng Hạ). Quán bán buổi sáng đến đầu giờ chiều.",
                "Bun Ca Hanh Beo, dipping fish noodles, bun ca cham, Nguyen Thai Hoc, Ba Dinh",
                "Where can I eat dipping fish noodles (bún cá chấm)? Bun Ca Hanh Beo",
                "Bún cá Hạnh Béo at 30 Nguyễn Thái Học is one of the dipping-fish-noodle (bún cá chấm) shops recommended by the press in Hanoi, alongside Bà Tâm's at 80 Láng Hạ. Open from morning to early afternoon."),
            new("Sadhu", "N04 Hoàng Đạo Thúy", "https://dantri.com.vn/du-lich/kham-pha-5-quan-chay-o-ha-noi-co-khong-gian-dep-do-an-tinh-te-20251007141635115.htm", "Sadhu Buffet Chay, Chay Sadhu", 21.0087011, 105.8007341, "Mo,Tu,We,Th,Fr,Sa,Su 10:30-22:00",
                "Sadhu, buffet chay, nhà hàng chay, đồ chay, Hoàng Đạo Thúy, Cầu Giấy",
                "Ăn buffet chay ở đâu? Sadhu",
                "Sadhu ở N04 Hoàng Đạo Thúy là nhà hàng buffet chay kết hợp món chay truyền thống và hiện đại: gỏi trường xuân (dừa non, rau cần), gỏi Thiết Quân Âm (bông chuối, lạc rang), gỏi sắn, nem cuộn, bắp ram chiên cốm, cơm chiên nghệ sen, cháo nấm, bánh đúc nóng. Không gian lịch sự, trang trí hơi hướng Phật giáo.",
                "Sadhu, vegetarian buffet, vegan restaurant, vegetarian, Hoang Dao Thuy, Cau Giay",
                "Where is a vegetarian buffet? Sadhu",
                "Sadhu at N04 Hoàng Đạo Thúy is a vegetarian buffet mixing traditional and modern meat-free cooking: young-coconut and water-celery salad, banana-blossom salad with roasted peanuts, jicama salad, crispy rolls, corn fritters with young green rice, turmeric-lotus fried rice, mushroom porridge and hot rice cake. The dining room is elegant, with Buddhist-inspired decor."),
            new("JoSeon Ok", "Lô B05 TT4 Trần Văn Lai", "https://dantri.com.vn/du-lich/top-5-quan-thit-nuong-ngon-thu-hut-gioi-tre-khu-vuc-my-dinh-20251029190237873.htm", "Nhà hàng JoSeon Ok, Joseon Ok", 21.0169752, 105.777775, "Mo,Tu,We,Th,Fr,Sa,Su 11:00-23:00",
                "JoSeon Ok, thịt nướng Hàn Quốc, BBQ Hàn Quốc, Mỹ Đình, Trần Văn Lai, phố Hàn",
                "Ăn thịt nướng Hàn Quốc ở Mỹ Đình? JoSeon Ok",
                "JoSeon Ok ở lô B05 TT4 phố Trần Văn Lai (khu Mỹ Đình) là quán thịt nướng Hàn Quốc: thịt tẩm ướp vừa miệng, ăn kèm kim chi, trứng hấp, bánh gạo cay được tiếp liên tục. Có phòng riêng cho nhóm đông và khu nướng ngoài trời.",
                "JoSeon Ok, Korean BBQ, Korean barbecue, My Dinh, Tran Van Lai, Korean town",
                "Where can I eat Korean BBQ in My Dinh? JoSeon Ok",
                "JoSeon Ok at lot B05 TT4, Trần Văn Lai street (My Dinh) is a Korean barbecue place: well-marinated meat with free-flowing kimchi, steamed egg and spicy rice cakes. There are private rooms for big groups and an outdoor grilling area."),
            new("Yooksiri", "119-TT3 KĐT Sông Đà", "https://dantri.com.vn/du-lich/top-5-quan-thit-nuong-ngon-thu-hut-gioi-tre-khu-vuc-my-dinh-20251029190237873.htm", "Nhà hàng Yooksiri, Yooksiri BBQ", 21.0163496, 105.7769741, "Mo,Tu,We,Th,Fr,Sa,Su 10:30-22:00",
                "Yooksiri, thịt nướng Hàn Quốc, BBQ Hàn Quốc, Mỹ Đình, Sông Đà, người Hàn",
                "Quán nướng Hàn Quốc nào nhiều người Hàn ăn? Yooksiri",
                "Yooksiri ở 119-TT3 khu đô thị Sông Đà (Mỹ Đình) phục vụ thịt tươi không tẩm ướp — ba chỉ heo, sườn bò, nạc vai — nướng trên than hồng, kèm kim chi, canh tương đậu, bánh gạo cay. Quán là điểm hẹn của cộng đồng người Hàn sống ở Mỹ Đình.",
                "Yooksiri, Korean BBQ, Korean barbecue, My Dinh, Song Da, Korean community",
                "Which Korean BBQ do Koreans in Hanoi go to? Yooksiri",
                "Yooksiri at 119-TT3, Sông Đà urban area (My Dinh) serves fresh, unmarinated meat — pork belly, beef ribs, pork shoulder — grilled over charcoal, with kimchi, soybean-paste stew and spicy rice cakes. It is a gathering spot for the Korean community living in My Dinh."),
            new("Taebaeksan", "Kiot 3A CT5 Sông Đà Mễ Trì", "https://dantri.com.vn/du-lich/top-5-quan-thit-nuong-ngon-thu-hut-gioi-tre-khu-vuc-my-dinh-20251029190237873.htm", "Nhà hàng Taebaeksan", 21.018757, 105.7808969, "Mo,Tu,We,Th,Fr,Sa,Su 10:30-00:00",
                "Taebaeksan, thịt nướng Hàn Quốc, hanbok, BBQ Hàn Quốc, Mễ Trì, Sông Đà",
                "Quán nướng Hàn Quốc nào cho mặc hanbok? Taebaeksan",
                "Taebaeksan ở kiot 3A chung cư CT5 Sông Đà (Mễ Trì) giữ phong vị Hàn truyền thống: thịt bò tẩm ướp nướng than hồng, cắt dày, kèm kim chi, củ cải muối, rau cuốn, sốt tương đậu. Không gian tường gỗ, đèn lồng, bàn thấp như phim trường cổ trang; khách có thể mượn hanbok để chụp ảnh.",
                "Taebaeksan, Korean BBQ, hanbok, Korean barbecue, Me Tri, Song Da",
                "Which Korean BBQ lets you wear hanbok? Taebaeksan",
                "Taebaeksan at kiosk 3A, CT5 Sông Đà building (Mễ Trì) keeps to traditional Korean flavours: marinated beef grilled over charcoal and cut thick, with kimchi, pickled radish, lettuce wraps and soybean dipping sauce. Wooden walls, lanterns and low tables feel like a period-drama set, and guests can borrow a hanbok for photos."),
            new("Ottugi", "29 ngõ 179 Đình Thôn", "https://dantri.com.vn/du-lich/top-5-quan-thit-nuong-ngon-thu-hut-gioi-tre-khu-vuc-my-dinh-20251029190237873.htm", "Nhà hàng Ottugi, Ottugi Korean Pork BBQ", 21.0176922, 105.7768856, "Mo,Tu,We,Th,Fr,Sa,Su 10:30-00:00",
                "Ottugi, thịt nướng Hàn Quốc, BBQ Hàn Quốc, Đình Thôn, Mỹ Đình",
                "Quán nướng Hàn Quốc chủ người Hàn ở Mỹ Đình? Ottugi",
                "Ottugi ở 29 ngõ 179 Đình Thôn (Mỹ Đình) tẩm ướp theo công thức của chủ quán người Hàn: ba chỉ, nạc vai, nọng cổ nướng than hồng, ăn kèm kim chi, trứng hấp và rau cuốn. Không gian hoài cổ Hàn Quốc với ảnh cũ, đèn vàng, bàn ghế gỗ mộc.",
                "Ottugi, Korean BBQ, Korean pork barbecue, Dinh Thon, My Dinh",
                "Is there a Korean-owned BBQ in My Dinh? Ottugi",
                "Ottugi at 29 ngõ 179 Đình Thôn (My Dinh) marinates to its Korean owner's recipe: pork belly, shoulder and neck grilled over charcoal, with kimchi, steamed egg and lettuce wraps. The room has a retro Korean feel — old photos, warm lights and plain wooden furniture."),
            new("Hẻm Quán", "96 Chùa Hà", "https://vnexpress.net/10-nha-hang-cho-hoi-nhom-dip-8-3-o-ha-noi-va-tp-hcm-4856957.html", null, 21.0396057, 105.7944295, "Mo,Tu,We,Th,Fr,Sa,Su 10:00-23:30",
                "Hẻm Quán, món miền Tây, lẩu mắm, cá kèo, đặc sản Nam Bộ, Chùa Hà, Cầu Giấy",
                "Ăn món miền Tây ở Hà Nội? Hẻm Quán",
                "Hẻm Quán ở 96 Chùa Hà mạnh về món miền Tây: gỏi củ hũ dừa, cá kèo nướng và lẩu, lẩu mắm, gỏi bò trộn ba khía, lẩu cháo cá lóc, cơm cháy kho quẹt, bánh tráng Trảng Bàng; nhiều món đổi theo mùa. Quán nhiều cây xanh, không gian mở và có phòng riêng.",
                "Hem Quan, Mekong Delta food, southern Vietnamese food, lau mam, Chua Ha, Cau Giay",
                "Where can I eat Mekong Delta food in Hanoi? Hem Quan",
                "Hẻm Quán at 96 Chùa Hà specialises in Mekong Delta dishes: coconut-palm-heart salad, grilled goby and goby hotpot, fermented-fish hotpot, beef salad with salted crab, snakehead-fish porridge hotpot, crispy rice with kho quẹt dip and Trảng Bàng rice-paper rolls; many dishes change with the seasons. It is leafy and open, with private rooms."),
            new("Quán nhậu Tự Do", "19 ngõ 10 Nguyễn Văn Huyên", "https://vnexpress.net/10-nha-hang-cho-hoi-nhom-dip-8-3-o-ha-noi-va-tp-hcm-4856957.html", "Bia Tự Do, Tự Do", 21.0377901, 105.7972521, "Mo,Th,Fr,Sa,Su 09:00-23:55; Tu,We 00:00-23:55",
                "Quán nhậu Tự Do, quán nhậu, bia, lẩu, Nguyễn Văn Huyên, Cầu Giấy",
                "Đi nhậu nhóm đông ở Cầu Giấy? Quán nhậu Tự Do",
                "Quán nhậu Tự Do ở 19 ngõ 10 Nguyễn Văn Huyên thuộc chuỗi quán ăn và bia Tự Do, hợp nhóm khách trẻ thích uống bia; không gian mở, một số cơ sở có phòng riêng cho 20–100 người. Quán khá ồn, không hợp người thích yên tĩnh.",
                "Tu Do beer restaurant, Vietnamese beer restaurant, nhau, hotpot, Nguyen Van Huyen, Cau Giay",
                "Where can a big group go for beer and food in Cau Giay? Quan Nhau Tu Do",
                "Quán nhậu Tự Do at 19 ngõ 10 Nguyễn Văn Huyên belongs to the Tự Do beer-and-food chain, suited to young groups who like beer; it is open-plan, and some branches have private rooms for 20–100 people. It gets loud — not for those who want quiet."),
            new("Maison Sen Buffet", "90 Trần Thái Tông", "https://vnexpress.net/10-nha-hang-cho-hoi-nhom-dip-8-3-o-ha-noi-va-tp-hcm-4856957.html", "Maison Sen", 21.0306348, 105.7877666, "Mo,Tu,We,Th,Fr,Sa,Su 11:00-14:30,18:00-22:00",
                "Maison Sen Buffet, buffet hải sản, buffet Á Âu, Trần Thái Tông, Cầu Giấy",
                "Ăn buffet hải sản ở đâu? Maison Sen Buffet",
                "Maison Sen Buffet ở 90 Trần Thái Tông thuộc chuỗi buffet lâu đời ở Hà Nội, phong cách Á – Âu, tập trung hải sản và đồ nướng với hơn 100 món. Có phòng riêng cho nhóm 10–20 hoặc khoảng 40 khách.",
                "Maison Sen Buffet, seafood buffet, Asian European buffet, Tran Thai Tong, Cau Giay",
                "Where can I have a seafood buffet? Maison Sen Buffet",
                "Maison Sen Buffet at 90 Trần Thái Tông is part of a long-running Hanoi buffet chain mixing Asian and European food, focused on seafood and grills, with more than 100 dishes. Private rooms seat groups of 10–20 or about 40."),
            new("Ngan cháy tỏi Thủy Lương", "25 Nguyễn Khang", "https://vnexpress.net/cac-quan-an-yeu-thich-cua-cau-thu-tuyen-viet-nam-5113093.html", "Thủy Lương", 21.0159684, 105.8034483, "Mo,Tu,We,Th,Fr,Sa,Su 10:30-14:00,17:00-21:00",
                "Ngan cháy tỏi Thủy Lương, ngan cháy tỏi, miến trộn lòng, Nguyễn Khang, Cầu Giấy",
                "Ăn ngan cháy tỏi ở đâu? Ngan cháy tỏi Thủy Lương",
                "Ngan cháy tỏi Thủy Lương ở 25 Nguyễn Khang: ngan luộc, chặt, tẩm sốt theo công thức riêng chỉ bà Thủy và vợ chồng người cháu biết, rồi chiên ngập dầu — ngoài giòn, trong ngấm vị. Khoảng 90% khách gọi ngan cháy tỏi; miến trộn lòng xào thường hết sớm nhất. Đồ uống đặc trưng là nước quýt.",
                "Thuy Luong garlic duck, crispy garlic duck, ngan chay toi, Nguyen Khang, Cau Giay",
                "Where can I eat crispy garlic duck? Ngan Chay Toi Thuy Luong",
                "Ngan cháy tỏi Thủy Lương at 25 Nguyễn Khang boils and chops muscovy duck, marinates it in a secret sauce known only to Mrs Thủy and her nephew's family, then deep-fries it — crisp outside, well seasoned inside. About 90% of guests order it; the glass noodles with stir-fried offal sell out first. The house drink is tangerine juice."),
            new("Tohoku", "75 Trần Thái Tông", "https://vietnamnet.vn/nha-hang-nhat-ban-tohoku-cong-bo-chi-nhanh-chu-luc-tai-ha-noi-2540183.html", "Nhà hàng Tohoku, Tohoku Restaurant", 21.0333443, 105.7891234, "Mo,Tu,We,Th,Fr,Sa,Su 10:00-14:00,17:00-22:00",
                "Tohoku, món Nhật, nhà hàng Nhật, Trần Thái Tông, Cầu Giấy",
                "Ăn món Nhật ở Cầu Giấy? Tohoku",
                "Tohoku ở 75 Trần Thái Tông là nhà hàng Nhật, nguyên liệu tuyển chọn từ Nhật Bản. Ngoài không gian chung còn có phòng VIP cho tiếp khách, tiệc gia đình hay gặp gỡ riêng tư.",
                "Tohoku, Japanese food, Japanese restaurant, Tran Thai Tong, Cau Giay",
                "Where can I eat Japanese food in Cau Giay? Tohoku",
                "Tohoku at 75 Trần Thái Tông is a Japanese restaurant using ingredients sourced from Japan. Besides the main dining room it has VIP rooms for business meals, family parties or private gatherings."),
            new("Chè Lộc Tài", "76 Hàng Điếu", "https://vietnamnet.vn/7-quan-che-noi-tieng-o-phuong-hoan-kiem-dong-khach-suot-hang-chuc-nam-2557435.html", "Loc Tai House", 21.032253, 105.8467916, "Mo,Tu,We,Th,Fr,Sa,Su 11:00-22:30",
                "Chè Lộc Tài, chè, chè bưởi, chè sen long nhãn, bánh trôi tàu, Hàng Điếu, phố cổ",
                "Ăn chè ở phố cổ? Chè Lộc Tài",
                "Chè Lộc Tài ở 76 Hàng Điếu, quán chè của gia đình chị Nguyễn Thanh Thúy mở từ năm 2000, nằm trong căn nhà cổ đầy đồ cổ. Mùa hè có chè sen long nhãn, nhãn lồng bao sen, đậu đen thạch hoa nhài, chè cốm, chè bưởi; mùa đông có chè chuối nướng, bánh trôi tàu, chè sắn nóng.",
                "Che Loc Tai, Vietnamese sweet soup, che, pomelo sweet soup, Hang Dieu, Old Quarter",
                "Where can I eat chè (sweet soup) in the Old Quarter? Che Loc Tai",
                "Chè Lộc Tài at 76 Hàng Điếu, run by Ms Nguyễn Thanh Thúy's family since 2000, sits in an old house full of antiques. Summer favourites are lotus-seed and longan chè, longan stuffed with lotus seed, black beans with jasmine jelly, green-rice chè and pomelo chè; in winter, try grilled-banana chè, ginger rice balls (bánh trôi tàu) or hot cassava chè."),
            new("Phở cuốn Chinh Thắng", "7 Mạc Đĩnh Chi", "https://vietnamnet.vn/goi-y-8-quan-an-ngon-gan-lang-bac-du-khach-nen-thu-neu-du-lich-ha-noi-dip-le-2-9-2550873.html", null, 21.0464794, 105.8411679, "Mo,Tu,We,Th,Fr,Sa,Su 10:00-14:30,16:30-21:00",
                "Phở cuốn Chinh Thắng, phở cuốn, phở chiên phồng, Michelin, Mạc Đĩnh Chi, Trúc Bạch",
                "Ăn phở cuốn ở đâu? Phở cuốn Chinh Thắng",
                "Phở cuốn Chinh Thắng ở 7 Mạc Đĩnh Chi (gần hồ Trúc Bạch) được Michelin vinh danh hạng Michelin Selected. Phở cuốn gồm thịt bò thăn xào chín tới cuốn bánh phở bản to với rau thơm, chấm nước chua ngọt; quán còn có phở chiên giòn, chiên phồng, chiên trứng.",
                "Pho Cuon Chinh Thang, rolled pho, puffed fried pho, Michelin, Mac Dinh Chi, Truc Bach",
                "Where can I eat rolled pho (phở cuốn)? Pho Cuon Chinh Thang",
                "Phở cuốn Chinh Thắng at 7 Mạc Đĩnh Chi (near Trúc Bạch Lake) is on the Michelin Selected list. Its rolls wrap just-cooked beef tenderloin and herbs in wide pho sheets, dipped in sweet-and-sour sauce; it also does crispy fried pho, puffed fried pho and pho fried with egg."),
            new("Ốc anh Hói", "34 Trần Phú", "https://vnexpress.net/cam-nang-du-lich-ha-noi-dip-80-nam-quoc-khanh-2-9-4925489.html", "Ốc nóng Anh Hói", 21.0310474, 105.8429178, null,
                "Ốc anh Hói, ốc, ốc nóng, ăn ốc, Trần Phú, phố cổ",
                "Ăn ốc ở phố cổ? Ốc anh Hói",
                "Ốc anh Hói ở 34 Trần Phú là một điểm ăn ốc trong food tour phố cổ do travel và food blogger Ninh Tito gợi ý.",
                "Oc Anh Hoi, snails, Vietnamese snails, Tran Phu, Old Quarter",
                "Where can I eat snails in the Old Quarter? Oc Anh Hoi",
                "Ốc anh Hói at 34 Trần Phú is a snail spot on the Old Quarter food tour recommended by travel and food blogger Ninh Tito."),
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
                UPDATE hanoi_knowledge
                SET topic = 'Bún riêu Mai Thư – 60 Cửa Bắc',
                    aliases = 'Bún riêu Cửa Bắc, Bún riêu Lệ Quyên',
                    question = replace(question, 'Bún riêu Cửa Bắc', 'Bún riêu Mai Thư'),
                    answer = replace(answer, 'Bún riêu Cửa Bắc', 'Bún riêu Mai Thư'),
                    keywords = 'Bún riêu Mai Thư, ' || keywords
                WHERE category = 'food' AND topic = 'Bún riêu Cửa Bắc – 60 Cửa Bắc';
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var topics = string.Join(", ", Places.Select(p => Q($"{p.Name} – {p.Address}")));
            migrationBuilder.Sql($"DELETE FROM hanoi_knowledge WHERE category = 'food' AND topic IN ({topics});");
            migrationBuilder.Sql("""
                UPDATE hanoi_knowledge
                SET topic = 'Bún riêu Cửa Bắc – 60 Cửa Bắc',
                    aliases = NULL,
                    question = replace(question, 'Bún riêu Mai Thư', 'Bún riêu Cửa Bắc'),
                    answer = replace(answer, 'Bún riêu Mai Thư', 'Bún riêu Cửa Bắc'),
                    keywords = replace(keywords, 'Bún riêu Mai Thư, ', '')
                WHERE category = 'food' AND topic = 'Bún riêu Mai Thư – 60 Cửa Bắc';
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
