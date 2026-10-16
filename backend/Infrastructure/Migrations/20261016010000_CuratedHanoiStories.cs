using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Thay toàn bộ bài lịch sử / văn hoá trong KB bằng bộ viết tay đã soát.
    ///
    /// <para>Bộ cũ do tools/GenerateHanoiKb cho LLM tự sinh và sai rất nhiều — vd. trận Bạch Đằng 938
    /// gán cho Lý Thường Kiệt, Tuyên ngôn Độc lập "17/8/1945", Lê Lợi "thương nhân", Đền Đô (Bắc Ninh)
    /// "ở 36 Hàng Bạc", câu lẫn chữ Hán "率领". Chatbot kể lại y nguyên các lỗi đó.</para>
    ///
    /// <para>Bộ mới: mỗi bài 70–110 từ, chỉ sự kiện phổ biến, có nguồn; truyền thuyết ghi rõ "tương
    /// truyền"; không ghi quận/phường (đã sắp xếp lại từ 2025), không ghi giá / giờ cụ thể. Bài trùng
    /// chủ đề được gộp. Thêm truyện còn thiếu mà model hay bịa: Thánh Gióng, Sơn Tinh – Thủy Tinh,
    /// cầu Long Biên, Ngô Quyền, Lý Thường Kiệt.</para>
    ///
    /// <para>Bài cũ chỉ bị tắt (is_active = false), không xoá — Down bật lại. Hai bài mũ / áo của
    /// nút chạm (ShortenAccessoryStories) giữ nguyên. Sửa nội dung về sau: thêm migration UPDATE
    /// theo (topic, language), không sửa file này.</para>
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261016010000_CuratedHanoiStories")]
    public partial class CuratedHanoiStories : Migration
    {
        private static readonly string[] KeepTopics =
        {
            "Nón ba tầm Bắc Bộ three-tier conical hat",
            "Áo tứ thân Bắc Bộ four-panel traditional dress",
        };

        private sealed record Story(string Category, string Topic, string Language,
            string Question, string Keywords, string Answer, string Source);

        private const string H = "history";
        private const string C = "culture";

        private static readonly Story[] Stories =
        {
            // ── Hồ Gươm và quanh hồ ─────────────────────────────────────────────
            new(H, "Hồ Gươm – Hoan Kiem Lake", "vi",
                "Vì sao hồ Hoàn Kiếm gọi là Hồ Gươm? Kể truyền thuyết trả gươm",
                "Hồ Gươm, Hồ Hoàn Kiếm, Hoàn Kiếm, Lê Lợi, Lê Thái Tổ, gươm thần, Rùa Vàng, trả gươm, Lục Thủy, Sword Lake",
                "Hồ Gươm, tên chính là hồ Hoàn Kiếm, nằm giữa trung tâm Hà Nội. Tương truyền, Lê Lợi được Long Vương cho mượn gươm thần để đánh quân Minh. " +
                "Sau mười năm kháng chiến (1418–1427), ông lên ngôi vua, tức Lê Thái Tổ. Một lần vua dạo thuyền trên hồ, Rùa Vàng nổi lên xin lại gươm; " +
                "vua trả gươm, rùa ngậm gươm lặn xuống. Từ đó hồ mang tên Hoàn Kiếm, nghĩa là “trả gươm”. Trước đó hồ còn có tên Lục Thủy vì nước xanh quanh năm. " +
                "Giữa hồ là Tháp Rùa, phía bắc là đền Ngọc Sơn với cây cầu Thê Húc sơn đỏ.",
                "https://vi.wikipedia.org/wiki/Hồ_Hoàn_Kiếm"),
            new(H, "Hồ Gươm – Hoan Kiem Lake", "en",
                "Why is Hoan Kiem Lake called the Lake of the Returned Sword? The legend",
                "Hoan Kiem Lake, Ho Guom, Sword Lake, Lake of the Returned Sword, Le Loi, Le Thai To, golden turtle, magic sword, legend, Hồ Gươm, Hoàn Kiếm",
                "Hoan Kiem Lake, which locals call Hồ Gươm (Sword Lake), sits in the heart of Hanoi. Legend says Lê Lợi borrowed a magic sword from the Dragon King to fight the Ming army. " +
                "After ten years of resistance (1418–1427) he became king, known as Lê Thái Tổ. One day, boating on the lake, he saw a golden turtle rise and ask for the sword back; " +
                "the king returned it and the turtle dived away with it. The lake has been called Hoàn Kiếm, “returned sword”, ever since; before that it was Lục Thủy, the green-water lake. " +
                "Turtle Tower stands in the middle, and Ngọc Sơn Temple with its red Thê Húc bridge sits at the north end.",
                "https://en.wikipedia.org/wiki/Hoàn_Kiếm_Lake"),

            new(H, "Tháp Rùa – Turtle Tower", "vi",
                "Tháp Rùa giữa Hồ Gươm có từ bao giờ? Chuyện cụ Rùa Hồ Gươm",
                "Tháp Rùa, Turtle Tower, Hồ Gươm, Hồ Hoàn Kiếm, cụ Rùa, rùa Hồ Gươm, gò Rùa",
                "Tháp Rùa là ngọn tháp nhỏ trên gò Rùa giữa Hồ Gươm, được xây năm 1886 thời Pháp thuộc. Tháp ba tầng, cửa vòm nhọn kiểu phương Tây " +
                "nhưng đỉnh tháp lại mang dáng Á Đông, nên trông vừa lạ vừa quen. Khách không lên được tháp, chỉ ngắm từ bờ — đẹp nhất là buổi tối khi tháp lên đèn. " +
                "Hồ Gươm từng có những cụ rùa rất lớn thuộc loài rùa mai mềm; cá thể cuối cùng, được người Hà Nội trìu mến gọi là “cụ Rùa”, mất năm 2016.",
                "https://vi.wikipedia.org/wiki/Tháp_Rùa"),
            new(H, "Tháp Rùa – Turtle Tower", "en",
                "When was Turtle Tower on Hoan Kiem Lake built? The giant turtles of the lake",
                "Turtle Tower, Thap Rua, Tháp Rùa, Hoan Kiem Lake, Sword Lake, giant turtle, Cu Rua",
                "Turtle Tower is the small tower on a mound in the middle of Hoan Kiem Lake, built in 1886 during the French colonial period. " +
                "Its three storeys have pointed Western-style arches, yet the top has an East Asian feel, so it looks both foreign and familiar. " +
                "Visitors can't go up; you admire it from the shore, best at night when it is lit up. The lake was home to huge soft-shell turtles; " +
                "the last one, fondly called “Cụ Rùa” (Great-grandfather Turtle) by Hanoians, died in 2016.",
                "https://en.wikipedia.org/wiki/Turtle_Tower"),

            new(H, "Đền Ngọc Sơn – Ngoc Son Temple", "vi",
                "Đền Ngọc Sơn và cầu Thê Húc ở Hồ Gươm thờ ai? Tháp Bút Đài Nghiên",
                "Đền Ngọc Sơn, Ngoc Son Temple, cầu Thê Húc, The Huc bridge, Tháp Bút, Đài Nghiên, Văn Xương, Trần Hưng Đạo, Nguyễn Văn Siêu, Hồ Gươm",
                "Đền Ngọc Sơn nằm trên đảo Ngọc ở phía bắc Hồ Gươm, nối với bờ bằng cầu Thê Húc sơn đỏ — tên cầu nghĩa là “nơi đậu ánh nắng ban mai”. " +
                "Đền thờ Văn Xương Đế Quân, vị thần văn chương khoa cử, và Đức Thánh Trần Hưng Đạo. Ở lối vào có Tháp Bút khắc ba chữ “Tả thanh thiên” — viết lên trời xanh — " +
                "và Đài Nghiên hình nửa quả đào đặt trên lưng ba con cóc. Cầu, tháp và đài đều do nhà nho Nguyễn Văn Siêu cho dựng khi tu sửa đền giữa thế kỷ 19. " +
                "Trong đền còn trưng bày tiêu bản một cụ rùa lớn của hồ.",
                "https://vi.wikipedia.org/wiki/Đền_Ngọc_Sơn"),
            new(H, "Đền Ngọc Sơn – Ngoc Son Temple", "en",
                "Who is worshipped at Ngoc Son Temple? The Huc bridge and the Pen Tower",
                "Ngoc Son Temple, Đền Ngọc Sơn, The Huc Bridge, cầu Thê Húc, Pen Tower, Thap But, Van Xuong, Tran Hung Dao, Nguyen Van Sieu, Hoan Kiem Lake",
                "Ngoc Son Temple stands on Jade Island at the north end of Hoan Kiem Lake, reached by the red Thê Húc bridge, whose name means “perch of the morning sunlight”. " +
                "It honours Văn Xương, the god of literature and exams, and the general Trần Hưng Đạo. At the entrance, the Pen Tower bears the words “Tả thanh thiên”, writing on the blue sky, " +
                "next to an inkstone shaped like half a peach resting on three toads. The scholar Nguyễn Văn Siêu added the bridge, tower and inkstone when he restored the temple in the mid-19th century. " +
                "Inside you can also see a preserved giant turtle from the lake.",
                "https://en.wikipedia.org/wiki/Ngọc_Sơn_Temple"),

            // ── Kinh thành Thăng Long ───────────────────────────────────────────
            new(H, "Chiếu dời đô – Founding of Thang Long 1010", "vi",
                "Lý Thái Tổ dời đô về Thăng Long năm 1010 như thế nào? Vì sao gọi là Thăng Long?",
                "Chiếu dời đô, Lý Thái Tổ, Lý Công Uẩn, Thăng Long, rồng bay lên, Hoa Lư, Đại La, 1010, nghìn năm Thăng Long, định đô",
                "Năm 1010, vua Lý Thái Tổ (Lý Công Uẩn) ban Chiếu dời đô, chuyển kinh đô từ Hoa Lư (Ninh Bình) — vùng núi đá chật hẹp — ra thành Đại La bên sông Hồng, " +
                "nơi đất rộng, bằng phẳng, thuận đường thủy bộ. Tương truyền, khi thuyền vua cập bến thì thấy rồng vàng bay lên, nên vua đặt tên kinh đô mới là Thăng Long, " +
                "nghĩa là “rồng bay lên”. Từ đó Hà Nội có hơn một nghìn năm làm kinh đô; năm 2010 thành phố mừng đại lễ nghìn năm Thăng Long. " +
                "Tượng đài Lý Thái Tổ ngày nay đứng bên bờ Hồ Gươm.",
                "https://vi.wikipedia.org/wiki/Chiếu_dời_đô"),
            new(H, "Chiếu dời đô – Founding of Thang Long 1010", "en",
                "How did King Ly Thai To found Thang Long in 1010? Why is it called Thang Long?",
                "Ly Thai To, Ly Cong Uan, Thang Long, Edict on the Transfer of the Capital, Chiếu dời đô, rising dragon, Hoa Lu, Dai La, 1010, founding of Hanoi",
                "In 1010 King Lý Thái Tổ (Lý Công Uẩn) issued the Edict on the Transfer of the Capital, moving the court from Hoa Lư (Ninh Bình), a cramped land of limestone hills, " +
                "to the citadel of Đại La on the Red River, with wide flat land and good roads and waterways. Legend says that as his boat arrived, a golden dragon soared into the sky, " +
                "so he named the new capital Thăng Long, “rising dragon”. Hanoi has been a capital for over a thousand years since, and celebrated the millennium of Thăng Long in 2010. " +
                "A statue of Lý Thái Tổ now stands beside Hoan Kiem Lake.",
                "https://en.wikipedia.org/wiki/Edict_on_the_Transfer_of_the_Capital"),

            new(H, "Hoàng thành Thăng Long – Imperial Citadel", "vi",
                "Hoàng thành Thăng Long có gì? Di sản thế giới UNESCO",
                "Hoàng thành Thăng Long, Imperial Citadel, 18 Hoàng Diệu, Đoan Môn, điện Kính Thiên, rồng đá, hầm D67, UNESCO, di sản thế giới, khảo cổ",
                "Hoàng thành Thăng Long là trung tâm quyền lực của nước Việt qua nhiều triều đại, từ khi nhà Lý định đô năm 1010. " +
                "Khu khảo cổ 18 Hoàng Diệu, khai quật từ năm 2002, lộ ra nền móng cung điện, giếng nước và vô số hiện vật thời Lý, Trần, Lê chồng lớp lên nhau. " +
                "Năm 2010, đúng dịp nghìn năm Thăng Long, khu trung tâm Hoàng thành được UNESCO công nhận Di sản Thế giới. " +
                "Đến đây bạn sẽ thấy cổng Đoan Môn, nền điện Kính Thiên với đôi rồng đá, và cả hầm chỉ huy D67 thời kháng chiến chống Mỹ.",
                "https://vi.wikipedia.org/wiki/Hoàng_thành_Thăng_Long"),
            new(H, "Hoàng thành Thăng Long – Imperial Citadel", "en",
                "What is the Imperial Citadel of Thang Long? UNESCO World Heritage",
                "Imperial Citadel of Thang Long, Hoang Thanh Thang Long, 18 Hoang Dieu, Doan Mon, Kinh Thien palace, stone dragons, D67 bunker, UNESCO, World Heritage, archaeology",
                "The Imperial Citadel of Thăng Long was the seat of power for many Vietnamese dynasties, starting when the Lý dynasty made Thăng Long its capital in 1010. " +
                "Excavations at 18 Hoàng Diệu, begun in 2002, uncovered palace foundations, wells and countless artefacts from the Lý, Trần and Lê periods, layered on top of each other. " +
                "In 2010, the millennium of Thăng Long, the central sector was inscribed as a UNESCO World Heritage Site. " +
                "Highlights include the Đoan Môn gate, the Kính Thiên palace platform with its pair of stone dragons, and the D67 command bunker from the American War.",
                "https://en.wikipedia.org/wiki/Imperial_Citadel_of_Thăng_Long"),

            new(H, "Cột cờ Hà Nội – Hanoi Flag Tower", "vi",
                "Cột cờ Hà Nội xây năm nào và có ý nghĩa gì?",
                "Cột cờ Hà Nội, Hanoi Flag Tower, Gia Long, 1812, thành Hà Nội, 10/10/1954, giải phóng Thủ đô, Điện Biên Phủ",
                "Cột cờ Hà Nội được xây năm 1812, thời vua Gia Long, cùng với tòa thành Hà Nội của nhà Nguyễn. Tháp gạch cao khoảng 33 mét, " +
                "gồm ba tầng đế vuông nhỏ dần, thân tháp hình bát giác và vọng canh trên đỉnh. Khi người Pháp phá thành Hà Nội cuối thế kỷ 19, " +
                "cột cờ là một trong số ít công trình được giữ lại. Chiều 10 tháng 10 năm 1954, ngày tiếp quản Thủ đô, lá cờ đỏ sao vàng được kéo lên đỉnh cột cờ " +
                "trong lễ chào cờ lịch sử. Cột cờ nằm trên phố Điện Biên Phủ, cạnh khu Hoàng thành.",
                "https://vi.wikipedia.org/wiki/Cột_cờ_Hà_Nội"),
            new(H, "Cột cờ Hà Nội – Hanoi Flag Tower", "en",
                "When was the Hanoi Flag Tower built and why does it matter?",
                "Hanoi Flag Tower, Cot Co Ha Noi, Cột cờ, Gia Long, 1812, Hanoi citadel, liberation of Hanoi 1954, Dien Bien Phu street",
                "The Hanoi Flag Tower was built in 1812 under Emperor Gia Long, together with the Nguyễn-dynasty citadel of Hanoi. The brick tower is about 33 metres tall: " +
                "three square tiers narrowing upwards, an octagonal shaft and a lookout at the top. When the French demolished the citadel in the late 19th century, " +
                "the tower was one of the few structures they kept. On the afternoon of 10 October 1954, the day Vietnam took back the capital, the red flag with the yellow star " +
                "was raised on top in a historic ceremony. It stands on Điện Biên Phủ street, next to the Imperial Citadel.",
                "https://en.wikipedia.org/wiki/Flag_Tower_of_Hanoi"),

            new(H, "Cửa Bắc – North Gate", "vi",
                "Cửa Bắc thành Hà Nội có vết đạn đại bác gì? Hoàng Diệu giữ thành",
                "Cửa Bắc, Bắc Môn, Chính Bắc Môn, North Gate, Phan Đình Phùng, Hoàng Diệu, Nguyễn Tri Phương, vết đạn đại bác, Pháp đánh thành 1882",
                "Cửa Bắc, tên chữ Chính Bắc Môn, là cổng phía bắc của thành Hà Nội thời Nguyễn, xây năm 1805, trên phố Phan Đình Phùng. " +
                "Đây là một trong số ít dấu tích còn lại sau khi Pháp phá thành. Trên tường cổng còn rõ hai vết đạn đại bác của quân Pháp khi đánh thành năm 1882; " +
                "lần ấy Tổng đốc Hoàng Diệu giữ thành đến cùng rồi tuẫn tiết. Trên vọng lâu có ban thờ Hoàng Diệu và Nguyễn Tri Phương — người hy sinh khi Pháp đánh thành lần đầu năm 1873.",
                "https://vi.wikipedia.org/wiki/Cửa_Bắc_(Hà_Nội)"),
            new(H, "Cửa Bắc – North Gate", "en",
                "What are the cannonball marks on Hanoi's North Gate? Hoang Dieu",
                "North Gate, Cua Bac, Bac Mon, Cửa Bắc, Phan Dinh Phung street, Hoang Dieu, Nguyen Tri Phuong, cannonball marks, French attack 1882",
                "The North Gate (Cửa Bắc) was the northern entrance of Hanoi's Nguyễn-dynasty citadel, built in 1805 on what is now Phan Đình Phùng street. " +
                "It is one of the few pieces left after the French demolished the citadel. Two cannonball craters from the French assault of 1882 are still visible on its wall; " +
                "during that attack Governor Hoàng Diệu defended the citadel to the end and took his own life. Upstairs there is an altar to Hoàng Diệu and to Nguyễn Tri Phương, " +
                "who died when the French first attacked in 1873.",
                "https://vi.wikipedia.org/wiki/Cửa_Bắc_(Hà_Nội)"),

            new(H, "Ô Quan Chưởng – Old East Gate", "vi",
                "Ô Quan Chưởng là gì? Cửa ô duy nhất còn lại của Hà Nội",
                "Ô Quan Chưởng, Đông Hà Môn, cửa ô, Old East Gate, Thanh Hà, phố cổ, chưởng cơ, chợ Đồng Xuân",
                "Ô Quan Chưởng, tên chữ Đông Hà Môn, là cửa ô duy nhất còn lại của kinh thành Thăng Long xưa, nằm trên phố Thanh Hà trong khu phố cổ. " +
                "Cổng được xây năm 1749 và sửa lại năm 1817. Tương truyền, tên gọi bắt nguồn từ một viên Chưởng cơ đã chỉ huy quân giữ cửa ô, " +
                "chiến đấu đến cùng khi quân Pháp đánh thành năm 1873. Phía trên cổng là vọng lâu. Từ đây đi bộ vài phút là tới chợ Đồng Xuân.",
                "https://vi.wikipedia.org/wiki/Ô_Quan_Chưởng"),
            new(H, "Ô Quan Chưởng – Old East Gate", "en",
                "What is O Quan Chuong? The last surviving city gate of old Hanoi",
                "O Quan Chuong, Ô Quan Chưởng, Old East Gate, Dong Ha Mon, city gate, Thanh Ha street, Old Quarter, Dong Xuan market",
                "Ô Quan Chưởng, formally Đông Hà Môn, is the only surviving gate of the old city wall of Thăng Long, on Thanh Hà street in the Old Quarter. " +
                "It was built in 1749 and rebuilt in 1817. Legend says it is named after an officer (chưởng cơ) who commanded its guard and fought to the end " +
                "when the French attacked the city in 1873. A small watchtower sits on top, and Đồng Xuân market is a few minutes' walk away.",
                "https://en.wikipedia.org/wiki/Ô_Quan_Chưởng"),

            // ── Ba Đình ─────────────────────────────────────────────────────────
            new(H, "Quảng trường Ba Đình – Ba Dinh Square", "vi",
                "Chuyện gì diễn ra ở Quảng trường Ba Đình ngày 2/9/1945?",
                "Quảng trường Ba Đình, Ba Dinh Square, Tuyên ngôn Độc lập, 2/9/1945, Quốc khánh, Hồ Chí Minh, lễ thượng cờ, lễ hạ cờ",
                "Sáng ngày 2 tháng 9 năm 1945, tại vườn hoa Ba Đình, Chủ tịch Hồ Chí Minh đọc bản Tuyên ngôn Độc lập trước hàng chục vạn người, " +
                "khai sinh nước Việt Nam Dân chủ Cộng hòa. Ngày ấy trở thành ngày Quốc khánh. Quảng trường ngày nay rộng lớn với những ô cỏ xanh, " +
                "phía tây là Lăng Chủ tịch Hồ Chí Minh. Mỗi sáng sớm có lễ thượng cờ và mỗi tối có lễ hạ cờ do đội tiêu binh thực hiện — rất đáng xem nếu bạn dậy sớm.",
                "https://vi.wikipedia.org/wiki/Quảng_trường_Ba_Đình"),
            new(H, "Quảng trường Ba Đình – Ba Dinh Square", "en",
                "What happened at Ba Dinh Square on 2 September 1945?",
                "Ba Dinh Square, Quảng trường Ba Đình, Declaration of Independence, 2 September 1945, National Day, Ho Chi Minh, flag-raising ceremony",
                "On the morning of 2 September 1945, in Ba Đình garden, President Hồ Chí Minh read the Declaration of Independence to a crowd of hundreds of thousands, " +
                "founding the Democratic Republic of Vietnam. That day became Vietnam's National Day. Today the square is a vast expanse of green lawns, " +
                "with the Hồ Chí Minh Mausoleum on its west side. An honour guard raises the flag early every morning and lowers it every evening, worth getting up early for.",
                "https://en.wikipedia.org/wiki/Ba_Đình_Square"),

            new(H, "Lăng Chủ tịch Hồ Chí Minh – Ho Chi Minh Mausoleum", "vi",
                "Lăng Bác xây năm nào? Vào viếng Lăng Chủ tịch Hồ Chí Minh cần lưu ý gì?",
                "Lăng Bác, Lăng Chủ tịch Hồ Chí Minh, Ho Chi Minh Mausoleum, viếng lăng, Ba Đình, Nhà sàn Bác Hồ, Phủ Chủ tịch",
                "Lăng Chủ tịch Hồ Chí Minh nằm trên Quảng trường Ba Đình, nơi Bác đọc Tuyên ngôn Độc lập năm 1945. Lăng khởi công ngày 2/9/1973 và khánh thành ngày 29/8/1975; " +
                "thi hài Bác được gìn giữ bên trong. Khách vào viếng xếp hàng theo lối, giữ trật tự, mặc trang phục lịch sự và không mang máy ảnh vào phòng viếng. " +
                "Lăng chỉ mở buổi sáng, thường đóng cửa thứ Hai và thứ Sáu, và mỗi năm tạm đóng khoảng hai tháng để bảo dưỡng — bạn nên xem lịch trước khi đi. " +
                "Gần đó là Phủ Chủ tịch, Nhà sàn Bác Hồ và Chùa Một Cột.",
                "https://vi.wikipedia.org/wiki/Lăng_Chủ_tịch_Hồ_Chí_Minh"),
            new(H, "Lăng Chủ tịch Hồ Chí Minh – Ho Chi Minh Mausoleum", "en",
                "When was the Ho Chi Minh Mausoleum built? What should I know before visiting?",
                "Ho Chi Minh Mausoleum, Lăng Bác, Lang Bac, visiting rules, Ba Dinh Square, Presidential Palace, stilt house, dress code",
                "The Hồ Chí Minh Mausoleum stands on Ba Đình Square, where he read the Declaration of Independence in 1945. Construction began on 2 September 1973 " +
                "and it opened on 29 August 1975; his embalmed body lies inside. Visitors queue in line, keep quiet, dress modestly (no shorts or sleeveless tops) " +
                "and may not take cameras into the viewing hall. It opens in the morning only, is usually closed on Mondays and Fridays, and closes for about two months " +
                "each year for maintenance, so check the schedule before you go. The Presidential Palace, Uncle Hồ's stilt house and the One Pillar Pagoda are next door.",
                "https://en.wikipedia.org/wiki/Ho_Chi_Minh_Mausoleum"),

            new(H, "Chùa Một Cột – One Pillar Pagoda", "vi",
                "Kể sự tích Chùa Một Cột, vì sao chùa đặt trên một cột?",
                "Chùa Một Cột, One Pillar Pagoda, Diên Hựu, Lý Thái Tông, 1049, Quan Âm, tòa sen, Thiền Tuệ",
                "Chùa Một Cột, tên chữ là Diên Hựu, được vua Lý Thái Tông cho dựng năm 1049. Theo sử cũ, vua mộng thấy Phật Bà Quan Âm ngồi trên tòa sen, dắt vua lên đài. " +
                "Tỉnh dậy, vua kể lại với triều thần; nhà sư Thiền Tuệ khuyên vua dựng chùa, đặt tòa sen trên một cột đá giữa hồ như trong giấc mộng. " +
                "Dân gian còn kể vua cầu tự ở đây và sau đó có hoàng tử. Năm 1954, trước khi rút khỏi Hà Nội, quân Pháp cho nổ mìn phá chùa; năm 1955 chùa được dựng lại theo dáng cũ. " +
                "Chùa nằm ngay gần Lăng Chủ tịch Hồ Chí Minh.",
                "https://vi.wikipedia.org/wiki/Chùa_Một_Cột"),
            new(H, "Chùa Một Cột – One Pillar Pagoda", "en",
                "What is the legend of the One Pillar Pagoda? Why does it stand on one pillar?",
                "One Pillar Pagoda, Chùa Một Cột, Chua Mot Cot, Dien Huu, Ly Thai Tong, 1049, Goddess of Mercy, Quan Am, lotus, legend",
                "The One Pillar Pagoda, formally Diên Hựu, was built by King Lý Thái Tông in 1049. According to the old chronicles, the king dreamed that the Goddess of Mercy, " +
                "seated on a lotus throne, led him up onto the flower. When he told his court, the monk Thiền Tuệ advised him to build a temple shaped like that lotus, " +
                "set on a single stone pillar in a pond. Folk tales add that the king prayed here for a son and was soon blessed with a prince. " +
                "The French blew up the pagoda when they withdrew from Hanoi in 1954; it was rebuilt in its original form in 1955, right next to the Hồ Chí Minh Mausoleum.",
                "https://en.wikipedia.org/wiki/One_Pillar_Pagoda"),

            new(H, "Văn Miếu – Quốc Tử Giám – Temple of Literature", "vi",
                "Văn Miếu – Quốc Tử Giám có từ bao giờ? Bia tiến sĩ, Khuê Văn Các",
                "Văn Miếu, Quốc Tử Giám, Temple of Literature, trường đại học đầu tiên, bia tiến sĩ, 82 bia, Khuê Văn Các, Lý Thánh Tông, Lý Nhân Tông, 1070, 1076, cầu may thi cử",
                "Văn Miếu được vua Lý Thánh Tông cho dựng năm 1070 để thờ Khổng Tử. Năm 1076, vua Lý Nhân Tông lập Quốc Tử Giám ngay bên cạnh — được xem là trường đại học đầu tiên của Việt Nam. " +
                "Đặc biệt nhất là 82 tấm bia đá đặt trên lưng rùa, khắc tên những người đỗ tiến sĩ các khoa thi từ năm 1442 đến 1779; năm 2011, hệ thống bia được UNESCO ghi danh " +
                "Di sản tư liệu thế giới. Gác Khuê Văn Các ở sân thứ ba là biểu tượng của Hà Nội. Mùa thi, nhiều học sinh vẫn đến đây cầu may.",
                "https://vi.wikipedia.org/wiki/Văn_Miếu_–_Quốc_Tử_Giám"),
            new(H, "Văn Miếu – Quốc Tử Giám – Temple of Literature", "en",
                "When was the Temple of Literature built? The doctoral steles and Khue Van Cac",
                "Temple of Literature, Van Mieu, Quoc Tu Giam, Imperial Academy, first university, doctoral steles, stone turtles, Khue Van Cac, 1070, 1076",
                "The Temple of Literature (Văn Miếu) was built by King Lý Thánh Tông in 1070 to honour Confucius. In 1076 King Lý Nhân Tông founded the Imperial Academy " +
                "(Quốc Tử Giám) beside it, often called Vietnam's first university. Its treasure is 82 stone steles on the backs of stone turtles, engraved with the names " +
                "of doctoral laureates from the exams of 1442 to 1779; UNESCO added them to its Memory of the World register in 2011. " +
                "The Khuê Văn Các pavilion in the third courtyard is a symbol of Hanoi, and students still come here to pray for luck before exams.",
                "https://en.wikipedia.org/wiki/Temple_of_Literature,_Hanoi"),

            new(H, "Nhà tù Hỏa Lò – Hoa Lo Prison", "vi",
                "Nhà tù Hỏa Lò có lịch sử thế nào? Vì sao gọi là Hanoi Hilton?",
                "Nhà tù Hỏa Lò, Hỏa Lò, Hoa Lo Prison, Maison Centrale, Hanoi Hilton, tù chính trị, phi công Mỹ, John McCain",
                "Nhà tù Hỏa Lò được người Pháp xây từ năm 1896, hoàn thành năm 1901, tên tiếng Pháp là Maison Centrale; cái tên Hỏa Lò lấy theo làng nghề làm lò gốm, lò than " +
                "từng ở khu đất này. Thời Pháp thuộc, đây là nơi giam cầm hàng nghìn chiến sĩ cách mạng Việt Nam. Trong kháng chiến chống Mỹ, nơi đây giam phi công Mỹ bị bắn rơi, " +
                "trong đó có John McCain; họ mỉa mai gọi nó là “Hanoi Hilton”. Những năm 1990 phần lớn nhà tù bị phá để xây cao ốc; phần còn lại thành khu di tích mở cửa đón khách trên phố Hỏa Lò.",
                "https://vi.wikipedia.org/wiki/Nhà_tù_Hỏa_Lò"),
            new(H, "Nhà tù Hỏa Lò – Hoa Lo Prison", "en",
                "What is the history of Hoa Lo Prison, the Hanoi Hilton?",
                "Hoa Lo Prison, Hỏa Lò, Maison Centrale, Hanoi Hilton, political prisoners, American pilots, POW, John McCain",
                "Hỏa Lò Prison was built by the French between 1896 and 1901 as the Maison Centrale; the name Hỏa Lò, “fiery furnace”, comes from the kiln-making village " +
                "that once stood on the site. Under French rule it held thousands of Vietnamese revolutionaries. During the American War it held captured US pilots, " +
                "John McCain among them, who sarcastically called it the “Hanoi Hilton”. Most of the prison was torn down in the 1990s for a high-rise; " +
                "the remaining part is now a museum on Hỏa Lò street.",
                "https://en.wikipedia.org/wiki/Hỏa_Lò_Prison"),

            // ── Hồ Tây và đền chùa quanh hồ ─────────────────────────────────────
            new(H, "Hồ Tây – West Lake", "vi",
                "Kể truyền thuyết Hồ Tây, sự tích trâu vàng hồ Kim Ngưu",
                "Hồ Tây, West Lake, Dâm Đàm, Lãng Bạc, trâu vàng, Kim Ngưu, truyền thuyết Hồ Tây, đạp xe quanh hồ",
                "Hồ Tây là hồ lớn nhất Hà Nội, rộng khoảng 500 héc-ta, xưa có tên đầm Dâm Đàm, hồ Lãng Bạc. Về địa chất, hồ là một khúc sông Hồng cũ bị bồi lấp mà thành. " +
                "Dân gian lại kể chuyện trâu vàng: một con trâu vàng ở phương Bắc nghe tiếng chuông đồng ngân vang, tưởng tiếng mẹ gọi, chạy về tìm; " +
                "chuông bị ném xuống nước, trâu sục sạo mãi không thấy, giẫm đất thành hồ — vì thế hồ còn có tên hồ Kim Ngưu. " +
                "Quanh hồ có chùa Trấn Quốc, đền Quán Thánh, Phủ Tây Hồ; vòng quanh hồ dài khoảng 17 km, rất hợp để đạp xe lúc hoàng hôn.",
                "https://vi.wikipedia.org/wiki/Hồ_Tây"),
            new(H, "Hồ Tây – West Lake", "en",
                "What is the legend of West Lake, the Golden Buffalo lake?",
                "West Lake, Ho Tay, Hồ Tây, Golden Buffalo, Kim Nguu, legend, Lang Bac, cycling around the lake, sunset",
                "West Lake (Hồ Tây) is Hanoi's largest lake, about 500 hectares, once called Dâm Đàm and Lãng Bạc. Geologically it is an old bend of the Red River that was cut off. " +
                "Folklore tells it differently: a golden buffalo in the north heard a great bronze bell ringing, mistook it for its mother's call and ran to find it; " +
                "the bell was thrown into the water, and the buffalo searched and stamped until the ground became a lake, which is why it is also called Golden Buffalo Lake (Kim Ngưu). " +
                "Trấn Quốc Pagoda, Quán Thánh Temple and Phủ Tây Hồ line its shores, and the roughly 17 km loop around it is lovely by bike at sunset.",
                "https://en.wikipedia.org/wiki/West_Lake_(Hanoi)"),

            new(H, "Hồ Trúc Bạch – Truc Bach Lake", "vi",
                "Vì sao gọi là hồ Trúc Bạch? Lụa Trúc Bạch, đường Cổ Ngư",
                "Hồ Trúc Bạch, Truc Bach Lake, lụa Trúc Bạch, chúa Trịnh, đê Cổ Ngư, đường Thanh Niên, John McCain",
                "Hồ Trúc Bạch vốn là một phần của Hồ Tây, bị ngăn ra bởi con đê Cổ Ngư mà dân làng ven hồ đắp từ thế kỷ 17 — chính là đường Thanh Niên ngày nay. " +
                "Tương truyền, chúa Trịnh dựng một cung bên hồ để giam những cung nữ phạm lỗi; các cung nữ dệt lụa sinh sống, thứ lụa trắng mịn ấy được gọi là lụa Trúc Bạch, " +
                "và hồ cũng mang tên ấy. Năm 1967, máy bay của phi công Mỹ John McCain bị bắn rơi xuống hồ; ven hồ còn tấm bia ghi dấu sự kiện.",
                "https://vi.wikipedia.org/wiki/Hồ_Trúc_Bạch"),
            new(H, "Hồ Trúc Bạch – Truc Bach Lake", "en",
                "Why is it called Truc Bach Lake? The Truc Bach silk story",
                "Truc Bach Lake, Hồ Trúc Bạch, Truc Bach silk, Trinh lords, Co Ngu causeway, Thanh Nien road, John McCain",
                "Trúc Bạch Lake was once part of West Lake until villagers built the Cổ Ngư causeway in the 17th century, today's Thanh Niên road, cutting it off. " +
                "Legend says the Trịnh lords built a palace by the lake to confine palace maids who had fallen out of favour; they lived by weaving a fine white silk " +
                "called Trúc Bạch silk, and the lake took the same name. In 1967 the plane of US pilot John McCain was shot down into the lake; a memorial stele marks the spot.",
                "https://en.wikipedia.org/wiki/Trúc_Bạch_Lake"),

            new(H, "Chùa Trấn Quốc – Tran Quoc Pagoda", "vi",
                "Chùa Trấn Quốc có từ bao giờ? Ngôi chùa cổ nhất Hà Nội",
                "Chùa Trấn Quốc, Tran Quoc Pagoda, chùa cổ nhất Hà Nội, Khai Quốc, Lý Nam Đế, Hồ Tây, cây bồ đề, bảo tháp, đường Thanh Niên",
                "Chùa Trấn Quốc được xem là ngôi chùa cổ nhất Hà Nội. Chùa có nguồn gốc từ thế kỷ 6, thời Lý Nam Đế, khi ấy tên là Khai Quốc và nằm ở bãi sông Hồng. " +
                "Năm 1615, vì bờ sông sạt lở, chùa được dời vào hòn đảo nhỏ trên Hồ Tây, đúng vị trí ngày nay; đến thời Lê thì đổi tên là Trấn Quốc. " +
                "Trong sân có cây bồ đề chiết từ cây bồ đề nơi Đức Phật thành đạo, do Tổng thống Ấn Độ tặng năm 1959, và một bảo tháp nhiều tầng. " +
                "Chùa nằm bên đường Thanh Niên, đẹp nhất lúc hoàng hôn.",
                "https://vi.wikipedia.org/wiki/Chùa_Trấn_Quốc"),
            new(H, "Chùa Trấn Quốc – Tran Quoc Pagoda", "en",
                "How old is Tran Quoc Pagoda, the oldest pagoda in Hanoi?",
                "Tran Quoc Pagoda, Chùa Trấn Quốc, oldest pagoda in Hanoi, Khai Quoc, Ly Nam De, West Lake, bodhi tree, stupa, Thanh Nien road",
                "Trấn Quốc is considered Hanoi's oldest pagoda. It dates back to the 6th century under Lý Nam Đế, when it was called Khai Quốc and stood on the Red River bank. " +
                "In 1615, as the riverbank eroded, it was moved to a small island on West Lake, where it stands today, and was later renamed Trấn Quốc. " +
                "The courtyard has a bodhi tree grown from a cutting of the tree under which the Buddha attained enlightenment, a gift from the President of India in 1959, " +
                "plus a tall multi-tiered stupa. It sits beside Thanh Niên road and is loveliest at sunset.",
                "https://en.wikipedia.org/wiki/Trấn_Quốc_Pagoda"),

            new(H, "Đền Quán Thánh – Quan Thanh Temple", "vi",
                "Đền Quán Thánh thờ ai? Tượng Huyền Thiên Trấn Vũ bằng đồng đen",
                "Đền Quán Thánh, Quan Thanh Temple, Trấn Vũ, Huyền Thiên Trấn Vũ, Thăng Long tứ trấn, tượng đồng đen, 1677, Ngũ Xã",
                "Đền Quán Thánh nằm ở góc đường Thanh Niên và phố Quán Thánh, gần Hồ Tây. Đền thờ Huyền Thiên Trấn Vũ, vị thần trấn giữ phương Bắc, " +
                "và là một trong “Thăng Long tứ trấn” — bốn ngôi đền thiêng canh giữ bốn phương kinh thành. Tương truyền đền có từ thời Lý. " +
                "Báu vật của đền là pho tượng Huyền Thiên Trấn Vũ bằng đồng đen đúc năm 1677, cao gần 4 mét, nặng khoảng 4 tấn — kiệt tác của thợ đúc đồng làng Ngũ Xã.",
                "https://vi.wikipedia.org/wiki/Đền_Quán_Thánh"),
            new(H, "Đền Quán Thánh – Quan Thanh Temple", "en",
                "Who is worshipped at Quan Thanh Temple? The black bronze statue",
                "Quan Thanh Temple, Đền Quán Thánh, Tran Vu, Huyen Thien Tran Vu, four guardian temples of Thang Long, black bronze statue, 1677, Ngu Xa",
                "Quán Thánh Temple stands at the corner of Thanh Niên road and Quán Thánh street, near West Lake. It honours Huyền Thiên Trấn Vũ, guardian god of the north, " +
                "and is one of the “four sacred guardians” of Thăng Long, the temples watching over the four directions of the capital. Tradition dates it to the Lý dynasty. " +
                "Its treasure is a black bronze statue of Trấn Vũ cast in 1677, nearly 4 metres tall and weighing about 4 tonnes, a masterpiece by the bronze casters of Ngũ Xã.",
                "https://en.wikipedia.org/wiki/Quán_Thánh_Temple"),

            new(H, "Đền Bạch Mã – Bach Ma Temple", "vi",
                "Kể sự tích đền Bạch Mã, con ngựa trắng giúp vua Lý xây thành",
                "Đền Bạch Mã, Bach Ma Temple, ngựa trắng, Long Đỗ, Thành hoàng Thăng Long, Hàng Buồm, phố cổ, Thăng Long tứ trấn, Lý Thái Tổ",
                "Đền Bạch Mã trên phố Hàng Buồm là ngôi đền cổ nhất khu phố cổ và là một trong Thăng Long tứ trấn, trấn giữ phía Đông. " +
                "Tương truyền, khi vua Lý Thái Tổ đắp thành Thăng Long, tường thành cứ đắp lên lại đổ. Vua cho người đến đền thờ thần Long Đỗ cầu đảo; " +
                "liền thấy một con ngựa trắng từ trong đền đi ra, chạy một vòng quanh kinh thành rồi biến mất. Vua cho đắp thành theo dấu chân ngựa, thành không đổ nữa. " +
                "Từ đó thần được phong làm Thành hoàng của Thăng Long, đền mang tên Bạch Mã — ngựa trắng.",
                "https://vi.wikipedia.org/wiki/Đền_Bạch_Mã"),
            new(H, "Đền Bạch Mã – Bach Ma Temple", "en",
                "What is the legend of Bach Ma Temple, the White Horse Temple?",
                "Bach Ma Temple, Đền Bạch Mã, White Horse Temple, Long Do, guardian spirit of Thang Long, Hang Buom street, Old Quarter, Ly Thai To",
                "Bạch Mã Temple on Hàng Buồm street is the oldest temple in the Old Quarter and one of the four guardian temples of Thăng Long, watching over the east. " +
                "Legend says that when King Lý Thái Tổ built the walls of Thăng Long, they kept collapsing. He sent people to pray at the shrine of the god Long Đỗ, " +
                "and a white horse walked out of the temple, circled the city and vanished. The king had the walls built along its hoofprints, and they stood firm. " +
                "The god became the guardian spirit of the capital, and the temple was named Bạch Mã, “White Horse”.",
                "https://en.wikipedia.org/wiki/Bạch_Mã_Temple"),

            new(H, "Phủ Tây Hồ – Tay Ho Temple", "vi",
                "Phủ Tây Hồ thờ ai? Đi lễ Phủ Tây Hồ đầu năm",
                "Phủ Tây Hồ, Tay Ho Temple, Mẫu Liễu Hạnh, thờ Mẫu, Đạo Mẫu, Hồ Tây, đi lễ đầu năm, rằm mùng một, bánh tôm, ốc",
                "Phủ Tây Hồ nằm trên một bán đảo nhô ra Hồ Tây. Phủ thờ Mẫu Liễu Hạnh, vị thánh mẫu được tôn kính bậc nhất trong tín ngưỡng thờ Mẫu của người Việt — " +
                "thực hành tín ngưỡng thờ Mẫu Tam phủ được UNESCO ghi danh năm 2016. Ngày rằm, mùng một và dịp đầu năm, người Hà Nội đến đây rất đông để dâng lễ cầu bình an, " +
                "buôn may bán đắt. Lễ xong, nhiều người ghé các hàng ốc, bánh tôm ven hồ ngay cạnh phủ.",
                "https://vi.wikipedia.org/wiki/Phủ_Tây_Hồ"),
            new(H, "Phủ Tây Hồ – Tay Ho Temple", "en",
                "Who is worshipped at Phu Tay Ho? Visiting the temple at New Year",
                "Phu Tay Ho, Phủ Tây Hồ, Tay Ho Temple, Mother Goddess, Lieu Hanh, Dao Mau, West Lake, New Year prayers, full moon",
                "Phủ Tây Hồ sits on a small peninsula jutting into West Lake. It honours Mother Goddess Liễu Hạnh, the most revered figure in the Vietnamese worship of Mother Goddesses, " +
                "a practice UNESCO recognised as Intangible Cultural Heritage in 2016. On the 1st and 15th of each lunar month, and especially at New Year, " +
                "Hanoians crowd in to pray for health and good business. Afterwards many stop at the snail and shrimp-cake stalls right by the lake.",
                "https://en.wikipedia.org/wiki/Phủ_Tây_Hồ"),

            // ── Các bậc anh hùng ────────────────────────────────────────────────
            new(H, "Hai Bà Trưng – Trung Sisters", "vi",
                "Kể chuyện khởi nghĩa Hai Bà Trưng năm 40",
                "Hai Bà Trưng, Trưng Trắc, Trưng Nhị, Trung Sisters, khởi nghĩa năm 40, Mê Linh, Tô Định, nhà Hán, đền Đồng Nhân, đền Hạ Lôi",
                "Năm 40, hai chị em Trưng Trắc và Trưng Nhị ở Mê Linh phất cờ khởi nghĩa chống ách đô hộ của nhà Hán và viên thái thú tàn bạo Tô Định. " +
                "Nghĩa quân nhanh chóng giành lại 65 thành trì; Trưng Trắc lên ngôi vua, đóng đô ở Mê Linh. Năm 43, trước đạo quân lớn của Mã Viện, Hai Bà chiến đấu đến cùng và hy sinh. " +
                "Ở Hà Nội có đền Hai Bà Trưng ở Đồng Nhân và đền Hạ Lôi ở Mê Linh; tên Hai Bà được đặt cho nhiều con phố trên khắp cả nước.",
                "https://vi.wikipedia.org/wiki/Hai_Bà_Trưng"),
            new(H, "Hai Bà Trưng – Trung Sisters", "en",
                "Tell me about the Trung Sisters uprising in the year 40",
                "Trung Sisters, Hai Ba Trung, Trung Trac, Trung Nhi, uprising, year 40, Me Linh, Han dynasty, To Dinh, Dong Nhan temple",
                "In the year 40, the sisters Trưng Trắc and Trưng Nhị of Mê Linh rose up against Han Chinese rule and the cruel governor Tô Định. " +
                "Their army quickly freed 65 citadels, and Trưng Trắc was proclaimed queen with her capital at Mê Linh. In 43, facing the large army of Ma Yuan (Mã Viện), " +
                "the sisters fought to the end and died. Hanoi has the Hai Bà Trưng temple at Đồng Nhân and the Hạ Lôi temple in Mê Linh, and streets all over Vietnam bear their name.",
                "https://en.wikipedia.org/wiki/Trưng_sisters"),

            new(H, "Ngô Quyền – Bạch Đằng 938", "vi",
                "Kể trận Bạch Đằng năm 938 của Ngô Quyền",
                "Ngô Quyền, trận Bạch Đằng 938, sông Bạch Đằng, cọc gỗ, Nam Hán, Hoằng Tháo, chấm dứt Bắc thuộc, Cổ Loa, Đường Lâm",
                "Năm 938, Ngô Quyền đánh tan quân Nam Hán trên sông Bạch Đằng. Ông cho đóng cọc gỗ đầu bịt sắt dưới lòng sông, dùng thuyền nhẹ nhử giặc vào khi nước triều lên; " +
                "khi nước rút, cọc nhô lên, thuyền giặc vỡ nát, thái tử Hoằng Tháo tử trận. Chiến thắng này chấm dứt hơn một nghìn năm Bắc thuộc. " +
                "Năm 939, Ngô Quyền xưng vương, đóng đô ở Cổ Loa — nay thuộc Hà Nội. Quê ông ở làng cổ Đường Lâm (Sơn Tây, Hà Nội), nơi có lăng thờ ông.",
                "https://vi.wikipedia.org/wiki/Trận_Bạch_Đằng_(938)"),
            new(H, "Ngô Quyền – Bạch Đằng 938", "en",
                "Tell me about Ngo Quyen and the Battle of Bach Dang in 938",
                "Ngo Quyen, Battle of Bach Dang 938, Bach Dang river, wooden stakes, Southern Han, end of Chinese domination, Co Loa, Duong Lam",
                "In 938 Ngô Quyền crushed the Southern Han fleet on the Bạch Đằng river. He had iron-tipped wooden stakes driven into the riverbed and used light boats " +
                "to lure the enemy in at high tide; when the tide went out, the stakes rose and smashed their ships, and the Han prince Hoằng Tháo was killed. " +
                "The victory ended more than a thousand years of Chinese domination. In 939 Ngô Quyền declared himself king with his capital at Cổ Loa, now part of Hanoi; " +
                "his home village, the ancient village of Đường Lâm in Sơn Tây, keeps his tomb.",
                "https://en.wikipedia.org/wiki/Battle_of_Bạch_Đằng_(938)"),

            new(H, "Lý Thường Kiệt – Như Nguyệt 1077", "vi",
                "Lý Thường Kiệt đánh Tống, phòng tuyến sông Như Nguyệt và bài thơ Nam quốc sơn hà",
                "Lý Thường Kiệt, phòng tuyến Như Nguyệt, sông Như Nguyệt, sông Cầu, 1077, kháng chiến chống Tống, Nam quốc sơn hà, tuyên ngôn độc lập đầu tiên",
                "Lý Thường Kiệt là danh tướng thời Lý. Năm 1075, biết nhà Tống chuẩn bị xâm lược, ông chủ động đem quân đánh vào các căn cứ tập kết lương thảo của Tống " +
                "ở Ung Châu, Khâm Châu, Liêm Châu. Năm 1077, quân Tống kéo sang, ông lập phòng tuyến trên sông Như Nguyệt (sông Cầu) chặn đứng giặc. " +
                "Tương truyền giữa đêm, từ ngôi đền bên sông vang lên bài thơ “Nam quốc sơn hà” — “Sông núi nước Nam vua Nam ở” — khiến quân ta thêm phấn chấn. " +
                "Bài thơ thường được gọi là bản tuyên ngôn độc lập đầu tiên của nước ta.",
                "https://vi.wikipedia.org/wiki/Lý_Thường_Kiệt"),
            new(H, "Lý Thường Kiệt – Như Nguyệt 1077", "en",
                "Tell me about Ly Thuong Kiet, the Nhu Nguyet river battle and the poem Nam quoc son ha",
                "Ly Thuong Kiet, Nhu Nguyet river, Cau river, 1077, war against the Song, Nam quoc son ha, Mountains and Rivers of the Southern Country, first declaration of independence",
                "Lý Thường Kiệt was a great general of the Lý dynasty. In 1075, learning that the Song were preparing to invade, he struck first at their supply bases " +
                "in Yongzhou, Qinzhou and Lianzhou. When the Song army came in 1077, he held a defensive line on the Như Nguyệt (Cầu) river and stopped it. " +
                "Legend says that one night a poem rang out from a riverside temple: “Nam quốc sơn hà”, the mountains and rivers of the South belong to the Southern king, " +
                "lifting his soldiers' spirits. It is often called Vietnam's first declaration of independence.",
                "https://en.wikipedia.org/wiki/Lý_Thường_Kiệt"),

            new(H, "Lê Lợi – Khởi nghĩa Lam Sơn", "vi",
                "Kể về Lê Lợi và khởi nghĩa Lam Sơn chống quân Minh",
                "Lê Lợi, Lê Thái Tổ, khởi nghĩa Lam Sơn, Lam Sơn, quân Minh, Nguyễn Trãi, Chi Lăng, Xương Giang, Liễu Thăng, Bình Ngô đại cáo, 1418, 1427, 1428",
                "Năm 1418, Lê Lợi — một hào trưởng ở vùng Lam Sơn, Thanh Hóa — dựng cờ khởi nghĩa chống quân Minh đang đô hộ nước ta. Những năm đầu nghĩa quân nhiều lần bị vây khốn, " +
                "có lúc phải rút lên núi Chí Linh. Với mưu lược của Nguyễn Trãi, khởi nghĩa lớn mạnh dần; năm 1427, trận Chi Lăng – Xương Giang tiêu diệt viện binh Minh, " +
                "tướng Liễu Thăng tử trận. Năm 1428, Nguyễn Trãi viết Bình Ngô đại cáo và Lê Lợi lên ngôi, tức vua Lê Thái Tổ. " +
                "Ở Hà Nội, tượng đài Lê Thái Tổ đứng bên bờ Hồ Gươm — hồ gắn với truyền thuyết trả gươm của ông.",
                "https://vi.wikipedia.org/wiki/Khởi_nghĩa_Lam_Sơn"),
            new(H, "Lê Lợi – Khởi nghĩa Lam Sơn", "en",
                "Tell me about Le Loi and the Lam Son uprising against the Ming",
                "Le Loi, Le Thai To, Lam Son uprising, Ming dynasty, Nguyen Trai, Chi Lang, Xuong Giang, Lieu Thang, Great Proclamation, 1418, 1427, 1428",
                "In 1418 Lê Lợi, a local landowner in Lam Sơn, Thanh Hóa, raised a rebellion against the Ming occupation. In the early years his forces were often surrounded " +
                "and once had to retreat to Chí Linh mountain. With Nguyễn Trãi's strategy the uprising grew; in 1427 the battles of Chi Lăng and Xương Giang destroyed " +
                "the Ming relief army and its general Liễu Thăng was killed. In 1428 Nguyễn Trãi wrote the Great Proclamation (Bình Ngô đại cáo) and Lê Lợi became king, " +
                "known as Lê Thái Tổ. In Hanoi his statue stands beside Hoan Kiem Lake, the lake of his returned-sword legend.",
                "https://en.wikipedia.org/wiki/Lam_Sơn_uprising"),

            new(H, "Trần Hưng Đạo – Bạch Đằng 1288", "vi",
                "Kể về Trần Hưng Đạo và trận Bạch Đằng năm 1288 đánh quân Nguyên Mông",
                "Trần Hưng Đạo, Trần Quốc Tuấn, Đức Thánh Trần, trận Bạch Đằng 1288, quân Nguyên Mông, Hịch tướng sĩ, cọc gỗ, nhà Trần",
                "Trần Hưng Đạo, tên thật Trần Quốc Tuấn, con của An Sinh vương Trần Liễu, là vị tướng tài ba nhất thời Trần. Ông chỉ huy quân dân Đại Việt " +
                "đánh bại quân Nguyên Mông trong các cuộc kháng chiến năm 1285 và 1288; trước cuộc kháng chiến năm 1285, ông viết Hịch tướng sĩ khích lệ ba quân. " +
                "Năm 1288 trên sông Bạch Đằng, ông cho đóng cọc dưới lòng sông, nhử thuyền giặc vào lúc nước lớn rồi đánh khi nước rút; thuyền giặc mắc cọc, " +
                "cả đạo thủy quân bị tiêu diệt. Dân gian tôn ông là Đức Thánh Trần.",
                "https://vi.wikipedia.org/wiki/Trần_Hưng_Đạo"),
            new(H, "Trần Hưng Đạo – Bạch Đằng 1288", "en",
                "Tell me about Tran Hung Dao and the 1288 Battle of Bach Dang against the Mongols",
                "Tran Hung Dao, Tran Quoc Tuan, Duc Thanh Tran, Battle of Bach Dang 1288, Mongol Yuan invasion, Proclamation to the Officers, wooden stakes, Tran dynasty",
                "Trần Hưng Đạo, born Trần Quốc Tuấn, son of Prince Trần Liễu, was the greatest general of the Trần dynasty. He led Đại Việt to victory over the Mongol-Yuan invasions " +
                "of 1285 and 1288; before the 1285 war he wrote the famous Proclamation to the Officers to rally his army. In 1288 on the Bạch Đằng river he had stakes planted " +
                "in the riverbed, lured the enemy fleet in at high tide and attacked as the tide fell; the ships were impaled and the whole fleet was destroyed. " +
                "Vietnamese revere him as Saint Trần (Đức Thánh Trần).",
                "https://en.wikipedia.org/wiki/Trần_Hưng_Đạo"),

            // ── Truyền thuyết ───────────────────────────────────────────────────
            new(H, "Thánh Gióng – Saint Giong", "vi",
                "Kể truyện Thánh Gióng đánh giặc Ân",
                "Thánh Gióng, Phù Đổng Thiên Vương, Gióng, giặc Ân, ngựa sắt, roi sắt, tre ngà, làng Phù Đổng, núi Sóc, hội Gióng, UNESCO",
                "Ở làng Phù Đổng, ngoại thành Hà Nội ngày nay, có cậu bé lên ba vẫn chưa biết nói, biết cười. Khi giặc Ân kéo đến, nghe sứ giả nhà vua đi tìm người tài, " +
                "cậu bỗng cất tiếng xin ngựa sắt, roi sắt và áo giáp sắt. Từ đó Gióng lớn nhanh như thổi, cả làng góp gạo nuôi. Gióng nhảy lên ngựa sắt xông ra trận; " +
                "roi sắt gãy, Gióng nhổ những bụi tre bên đường quật vào giặc. Thắng giặc, Gióng phi ngựa lên núi Sóc rồi bay về trời. " +
                "Hội Gióng ở đền Phù Đổng và đền Sóc được UNESCO ghi danh Di sản văn hóa phi vật thể năm 2010.",
                "https://vi.wikipedia.org/wiki/Thánh_Gióng"),
            new(H, "Thánh Gióng – Saint Giong", "en",
                "Tell me the legend of Saint Giong (Thanh Giong)",
                "Saint Giong, Thanh Giong, Phu Dong Thien Vuong, iron horse, bamboo, An invaders, Phu Dong village, Soc mountain, Giong festival, UNESCO",
                "In Phù Đổng village, on the edge of today's Hanoi, there was a three-year-old boy who had never spoken or laughed. When the Ân invaders came and the king's envoy " +
                "searched for heroes, the boy suddenly spoke up and asked for an iron horse, an iron whip and iron armour. From then on Gióng grew at astonishing speed, " +
                "fed by the whole village's rice. He rode into battle; when the iron whip broke, he tore up clumps of bamboo by the road and swept the enemy away. " +
                "Victorious, he rode to Sóc mountain and flew up to heaven. The Gióng festivals at Phù Đổng and Sóc temples were inscribed by UNESCO in 2010.",
                "https://en.wikipedia.org/wiki/Thánh_Gióng"),

            new(H, "Sơn Tinh – Thủy Tinh – Mountain God and Water God", "vi",
                "Kể truyện Sơn Tinh Thủy Tinh, vì sao năm nào cũng có lũ",
                "Sơn Tinh, Thủy Tinh, Mị Nương, Hùng Vương, núi Tản Viên, Ba Vì, voi chín ngà, gà chín cựa, ngựa chín hồng mao, lũ lụt, truyền thuyết",
                "Vua Hùng thứ mười tám có người con gái xinh đẹp là Mị Nương. Hai chàng đến cầu hôn: Sơn Tinh, chúa vùng núi Tản Viên, và Thủy Tinh, chúa vùng nước thẳm. " +
                "Vua ra sính lễ: voi chín ngà, gà chín cựa, ngựa chín hồng mao. Sơn Tinh mang lễ đến trước và rước Mị Nương về núi. Thủy Tinh đến sau, nổi giận dâng nước đánh Sơn Tinh; " +
                "nước dâng bao nhiêu, núi cao lên bấy nhiêu, Thủy Tinh đành rút lui. Người xưa kể rằng năm nào Thủy Tinh cũng dâng nước báo thù — giải thích những mùa lũ ở đồng bằng Bắc Bộ. " +
                "Núi Tản Viên chính là núi Ba Vì, phía tây Hà Nội.",
                "https://vi.wikipedia.org/wiki/Sơn_Tinh_–_Thủy_Tinh"),
            new(H, "Sơn Tinh – Thủy Tinh – Mountain God and Water God", "en",
                "Tell me the legend of Son Tinh and Thuy Tinh, the Mountain God and the Water God",
                "Son Tinh, Thuy Tinh, Mountain God, Water God, Mi Nuong, Hung King, Tan Vien mountain, Ba Vi, floods, legend",
                "The eighteenth Hùng King had a beautiful daughter, Mị Nương. Two suitors came: Sơn Tinh, lord of Tản Viên mountain, and Thủy Tinh, lord of the deep waters. " +
                "The king asked for wedding gifts: an elephant with nine tusks, a rooster with nine spurs and a horse with nine red manes. Sơn Tinh arrived first and took Mị Nương home to his mountain. " +
                "Thủy Tinh, arriving late, flew into a rage and raised the waters against him, but however high the water rose, the mountain rose higher, and he had to retreat. " +
                "People say he still raises the floods every year in revenge, which explains the flood season of the northern delta. Tản Viên is Ba Vì mountain, west of Hanoi.",
                "https://en.wikipedia.org/wiki/Sơn_Tinh_–_Thủy_Tinh"),

            new(H, "Cầu Long Biên – Long Bien Bridge", "vi",
                "Cầu Long Biên xây năm nào, có câu chuyện gì?",
                "Cầu Long Biên, Long Bien Bridge, cầu Paul Doumer, sông Hồng, Daydé Pillé, Eiffel, ném bom, đường sắt, xe chạy bên trái",
                "Cầu Long Biên do người Pháp xây từ năm 1898 đến 1902, khi ấy mang tên cầu Paul Doumer theo tên viên Toàn quyền Đông Dương. " +
                "Cây cầu thép dài gần 1,7 km vắt qua sông Hồng, thuộc hàng dài nhất châu Á thời bấy giờ. Nhiều người nghĩ cầu do Gustave Eiffel thiết kế, " +
                "nhưng thực ra do hãng Daydé & Pillé xây dựng. Trong kháng chiến chống Mỹ, cầu bị ném bom nhiều lần, nhiều nhịp gãy rồi lại được nối. " +
                "Ngày nay cầu chỉ dành cho tàu hỏa, xe máy, xe đạp và người đi bộ — và xe chạy bên trái, khác hẳn mọi con đường khác ở Việt Nam.",
                "https://vi.wikipedia.org/wiki/Cầu_Long_Biên"),
            new(H, "Cầu Long Biên – Long Bien Bridge", "en",
                "When was Long Bien Bridge built and what is its story?",
                "Long Bien Bridge, Cầu Long Biên, Paul Doumer Bridge, Red River, Daydé Pillé, Eiffel myth, bombing, railway, left-hand traffic",
                "Long Biên Bridge was built by the French between 1898 and 1902 and first named after Paul Doumer, Governor-General of Indochina. " +
                "The steel bridge stretches almost 1.7 km across the Red River and was one of the longest in Asia at the time. Many people think Gustave Eiffel designed it, " +
                "but it was actually built by the firm Daydé & Pillé. During the American War it was bombed many times, its spans broken and patched again. " +
                "Today only trains, motorbikes, bicycles and pedestrians use it, and traffic keeps to the left, unlike any other road in Vietnam.",
                "https://en.wikipedia.org/wiki/Long_Biên_Bridge"),

            // ── Văn hoá: phố cổ ─────────────────────────────────────────────────
            new(C, "36 phố phường – Hanoi Old Quarter streets", "vi",
                "Vì sao gọi là 36 phố phường? Tên phố Hàng trong phố cổ Hà Nội",
                "36 phố phường, phố cổ Hà Nội, Old Quarter, phố Hàng, làng nghề, Hàng Bạc, Hàng Đường, Hàng Thiếc, Hàng Mã, phố đi bộ",
                "Khu phố cổ Hà Nội thường được gọi là “36 phố phường”; con số 36 mang tính ước lệ, thực tế khu phố có nhiều phố hơn thế. " +
                "Xưa kia, thợ thủ công từ các làng nghề quanh kinh thành kéo về đây lập phường, mỗi phố chuyên một mặt hàng, nên tên phố bắt đầu bằng chữ “Hàng”: " +
                "Hàng Bạc bán bạc, Hàng Đường bán đường, Hàng Thiếc làm đồ thiếc, Hàng Mã bán đồ mã. Nhiều phố nay đã đổi nghề, nhưng một số vẫn giữ nghề cũ. " +
                "Cách hay nhất để khám phá là đi bộ, nhất là tối cuối tuần khi các tuyến phố đi bộ quanh Hồ Gươm mở cửa.",
                "https://vi.wikipedia.org/wiki/Phố_cổ_Hà_Nội"),
            new(C, "36 phố phường – Hanoi Old Quarter streets", "en",
                "Why is the Old Quarter called the 36 streets? What do the Hang street names mean?",
                "36 streets, Old Quarter, Hanoi Old Quarter, Hang streets, craft guilds, Hang Bac, Hang Duong, Hang Thiec, Hang Ma, walking street",
                "Hanoi's Old Quarter is known as the “36 streets”, though the number is symbolic and there are actually more. Long ago, artisans from craft villages around the capital " +
                "settled here in guilds, each street specialising in one trade, which is why so many names start with Hàng, “goods”: Hàng Bạc for silver, Hàng Đường for sugar, " +
                "Hàng Thiếc for tinware, Hàng Mã for paper offerings. Many streets have changed trades, but some still keep the old one. " +
                "The best way to explore is on foot, especially on weekend evenings when the walking streets around Hoan Kiem Lake open.",
                "https://en.wikipedia.org/wiki/Hanoi_Old_Quarter"),

            new(C, "Phố Hàng Bạc – Hang Bac silver street", "vi",
                "Phố Hàng Bạc có lịch sử thế nào? Nghề kim hoàn, đình Kim Ngân",
                "Hàng Bạc, Hang Bac, phố bạc, nghề kim hoàn, đúc bạc nén, Lưu Xuân Tín, Châu Khê, đình Kim Ngân, phố cổ",
                "Hàng Bạc là một trong những phố cổ nhất khu 36 phố phường, xưa là nơi đúc bạc nén và chế tác đồ trang sức. " +
                "Tương truyền, thế kỷ 15 quan Thượng thư Lưu Xuân Tín được giao lập xưởng đúc bạc nén cho triều đình ở đây, đưa thợ từ quê nhà Châu Khê (Hải Dương) ra làm. " +
                "Thợ kim hoàn các làng cùng dựng đình Kim Ngân ngay trên phố để thờ tổ nghề. Ngày nay dọc phố vẫn còn nhiều cửa hàng vàng bạc, xen giữa những ngôi nhà ống cổ.",
                "https://vi.wikipedia.org/wiki/Phố_Hàng_Bạc"),
            new(C, "Phố Hàng Bạc – Hang Bac silver street", "en",
                "What is the history of Hang Bac, the silver street?",
                "Hang Bac, Hàng Bạc, silver street, silversmiths, silver ingots, Luu Xuan Tin, Chau Khe, Kim Ngan communal house, Old Quarter",
                "Hàng Bạc is one of the oldest streets of the Old Quarter, where silver ingots were once cast and jewellery made. Legend says that in the 15th century " +
                "the official Lưu Xuân Tín was ordered to set up a mint for the royal court here and brought silversmiths from his home village of Châu Khê. " +
                "The craftsmen built the Kim Ngân communal house on the street to honour the founders of their trade. Gold and silver shops still line the street today, " +
                "between old tube houses.",
                "https://vi.wikipedia.org/wiki/Phố_Hàng_Bạc"),

            new(C, "Phố Hàng Mã – Hang Ma street", "vi",
                "Phố Hàng Mã bán gì? Hàng Mã mùa Trung thu",
                "Hàng Mã, Hang Ma, đồ mã, vàng mã, Trung thu, đèn ông sao, đầu lân, đồ trang trí Tết, phố cổ",
                "Hàng Mã xưa là phố bán đồ mã — những đồ vàng mã bằng giấy dùng để đốt trong các dịp cúng lễ. Ngày nay phố còn nổi tiếng là nơi bán đồ trang trí theo mùa: " +
                "đèn ông sao, đầu lân và đồ chơi dịp Trung thu, câu đối và đồ trang trí đỏ rực dịp Tết, cả đồ trang trí Giáng sinh. " +
                "Mùa Trung thu, Hàng Mã và các phố quanh đó rực đèn, đông nghịt người đi chơi và chụp ảnh.",
                "https://vi.wikipedia.org/wiki/Phố_Hàng_Mã"),
            new(C, "Phố Hàng Mã – Hang Ma street", "en",
                "What is sold on Hang Ma street? Hang Ma at Mid-Autumn Festival",
                "Hang Ma, Hàng Mã, paper offerings, votive paper, Mid-Autumn Festival, star lanterns, lion heads, Tet decorations, Old Quarter",
                "Hàng Mã was traditionally the street of votive paper goods, paper offerings burned at ceremonies. Today it is also famous for seasonal decorations: " +
                "star lanterns, lion-dance heads and toys for the Mid-Autumn Festival, red couplets and ornaments for Tết, even Christmas decorations. " +
                "Around Mid-Autumn, Hàng Mã and the nearby streets glow with lanterns and fill with families and photographers.",
                "https://vi.wikipedia.org/wiki/Phố_Hàng_Mã"),

            new(C, "Nhà ống phố cổ – Old Quarter tube houses", "vi",
                "Vì sao nhà ở phố cổ Hà Nội hẹp và dài? Nhà ống",
                "nhà ống, tube house, kiến trúc phố cổ, nhà hẹp dài, sân trời, 87 Mã Mây, ngôi nhà di sản",
                "Nhà ống là kiểu nhà đặc trưng của phố cổ Hà Nội: mặt tiền hẹp chỉ vài mét nhưng kéo sâu vào trong có khi tới vài chục mét. " +
                "Người ta thường giải thích rằng nhà nào cũng muốn có một khoảng mặt phố để buôn bán, nên các lô đất bị chia hẹp và dài. " +
                "Bên trong thường có gian bán hàng ở ngoài, sân trời ở giữa lấy ánh sáng và gió, rồi đến chỗ ở phía sau. " +
                "Muốn xem một ngôi nhà ống còn gần như nguyên vẹn, bạn ghé Ngôi nhà di sản 87 Mã Mây.",
                "https://vi.wikipedia.org/wiki/Phố_cổ_Hà_Nội"),
            new(C, "Nhà ống phố cổ – Old Quarter tube houses", "en",
                "Why are Old Quarter houses so narrow and long? Tube houses",
                "tube house, nha ong, Old Quarter architecture, narrow houses, courtyard, 87 Ma May, heritage house",
                "The tube house is the signature building of Hanoi's Old Quarter: a facade only a few metres wide that runs back for tens of metres. " +
                "The usual explanation is that every family wanted a piece of street frontage to trade from, so plots were divided narrow and deep. " +
                "Inside there is typically a shop at the front, an open-air courtyard in the middle for light and air, and living quarters at the back. " +
                "To see one preserved almost intact, visit the heritage house at 87 Mã Mây.",
                "https://en.wikipedia.org/wiki/Tube_house"),

            new(C, "Khu phố Pháp – French Quarter", "vi",
                "Khu phố Pháp ở Hà Nội có gì? Nhà hát Lớn, Nhà thờ Lớn",
                "khu phố Pháp, French Quarter, Nhà hát Lớn, Nhà thờ Lớn, Phủ Chủ tịch, biệt thự Pháp, Tràng Tiền, Phan Đình Phùng, kiến trúc Pháp",
                "Phía nam Hồ Gươm là khu phố người Pháp quy hoạch từ cuối thế kỷ 19: đường rộng thẳng tắp, hàng cây cổ thụ hai bên và những biệt thự mái ngói, cửa chớp. " +
                "Nổi bật nhất là Nhà hát Lớn Hà Nội, hoàn thành năm 1911, lấy cảm hứng từ nhà hát Opéra Garnier ở Paris. Phía tây Hồ Gươm có Nhà thờ Lớn xây năm 1886 " +
                "theo phong cách Gothic; ở khu Ba Đình có Phủ Chủ tịch — dinh Toàn quyền Đông Dương xưa. Dạo các phố Tràng Tiền, Lý Thái Tổ, Phan Đình Phùng, " +
                "bạn sẽ thấy một Hà Nội rất khác phố cổ.",
                "https://vi.wikipedia.org/wiki/Nhà_hát_Lớn_Hà_Nội"),
            new(C, "Khu phố Pháp – French Quarter", "en",
                "What is in Hanoi's French Quarter? Opera House and St Joseph's Cathedral",
                "French Quarter, Hanoi Opera House, St Joseph's Cathedral, Presidential Palace, French villas, colonial architecture, Trang Tien, Phan Dinh Phung",
                "South of Hoan Kiem Lake lies the quarter the French laid out from the late 19th century: wide straight avenues, old shade trees and tiled villas with shutters. " +
                "Its star is the Hanoi Opera House, completed in 1911 and inspired by the Palais Garnier in Paris. West of the lake stands St Joseph's Cathedral (1886) " +
                "in Gothic style, and in Ba Đình is the Presidential Palace, once the Governor-General's residence. Stroll along Tràng Tiền, Lý Thái Tổ or Phan Đình Phùng " +
                "and you'll see a very different Hanoi from the Old Quarter.",
                "https://en.wikipedia.org/wiki/Hanoi_Opera_House"),

            // ── Văn hoá: nghệ thuật, lễ tết ─────────────────────────────────────
            new(C, "Múa rối nước – Water puppetry", "vi",
                "Múa rối nước có từ bao giờ? Chú Tễu, xem múa rối ở Hà Nội",
                "múa rối nước, water puppetry, chú Tễu, rối nước, Nhà hát Múa rối Thăng Long, đồng bằng sông Hồng, thời Lý",
                "Múa rối nước là nghệ thuật dân gian của các làng quê đồng bằng sông Hồng, có từ thời Lý — một tấm bia năm 1121 đã nhắc đến trò diễn rối trên nước. " +
                "Sân khấu là mặt ao hoặc bể nước; người điều khiển đứng sau tấm mành tre, ngâm mình dưới nước tới thắt lưng, dùng sào và dây điều khiển những con rối gỗ sơn son thếp vàng. " +
                "Nhân vật quen thuộc nhất là chú Tễu bụng phệ, hay pha trò. Các tích trò kể về đời sống làng quê: cày cấy, câu ếch, đánh vật, múa rồng. " +
                "Ở Hà Nội, bạn có thể xem tại Nhà hát Múa rối Thăng Long cạnh Hồ Gươm.",
                "https://vi.wikipedia.org/wiki/Múa_rối_nước"),
            new(C, "Múa rối nước – Water puppetry", "en",
                "How old is water puppetry? Where can I see a water puppet show in Hanoi?",
                "water puppetry, mua roi nuoc, Teu, water puppets, Thang Long Water Puppet Theatre, Red River delta, Ly dynasty",
                "Water puppetry is a folk art of the Red River delta villages that goes back to the Lý dynasty; a stele from 1121 already mentions puppet shows on water. " +
                "The stage is a pond or pool; puppeteers stand waist-deep in water behind a bamboo screen, steering lacquered wooden puppets with long poles and strings. " +
                "The best-loved character is Tễu, a pot-bellied joker. The scenes show village life: ploughing, catching frogs, wrestling, dragon dances. " +
                "In Hanoi you can watch a show at the Thăng Long Water Puppet Theatre by Hoan Kiem Lake.",
                "https://en.wikipedia.org/wiki/Water_puppetry"),

            new(C, "Ca trù", "vi",
                "Ca trù là gì? Nghe ca trù ở Hà Nội",
                "ca trù, hát ả đào, hát cô đầu, đàn đáy, phách, trống chầu, ca nương, UNESCO 2009, di sản cần bảo vệ khẩn cấp",
                "Ca trù, còn gọi là hát ả đào hay hát cô đầu, là lối hát thính phòng có từ nhiều thế kỷ trước, từng rất thịnh ở Thăng Long. " +
                "Một chầu hát có ba người: ca nương vừa hát vừa gõ phách, kép đàn chơi đàn đáy, và quan viên cầm trống chầu, đánh trống để khen chê. " +
                "Lời ca trù thường là thơ của các danh nho như Nguyễn Công Trứ, Cao Bá Quát. Năm 2009, ca trù được UNESCO ghi danh là di sản văn hóa phi vật thể " +
                "cần bảo vệ khẩn cấp. Ở phố cổ vẫn có các câu lạc bộ biểu diễn ca trù cho du khách.",
                "https://vi.wikipedia.org/wiki/Ca_trù"),
            new(C, "Ca trù", "en",
                "What is ca tru? Where can I hear it in Hanoi?",
                "ca tru, ả đào, Vietnamese chamber music, dan day lute, clappers, praise drum, UNESCO 2009, urgent safeguarding",
                "Ca trù is a centuries-old form of chamber singing that once flourished in Thăng Long. A performance has three people: a female singer who keeps time " +
                "with bamboo clappers, a musician on the long-necked đàn đáy lute, and a connoisseur who strikes a small drum to praise or critique the singing. " +
                "The lyrics are often poems by scholars such as Nguyễn Công Trứ and Cao Bá Quát. In 2009 UNESCO listed ca trù as Intangible Cultural Heritage in need of urgent safeguarding. " +
                "Several clubs in the Old Quarter still perform it for visitors.",
                "https://en.wikipedia.org/wiki/Ca_trù"),

            new(C, "Tết Nguyên Đán – Lunar New Year", "vi",
                "Người Hà Nội đón Tết Nguyên Đán như thế nào? Phong tục ngày Tết",
                "Tết, Tết Nguyên Đán, Lunar New Year, bánh chưng, Lang Liêu, hoa đào, mâm ngũ quả, giao thừa, xông đất, lì xì, chợ hoa Hàng Lược",
                "Tết Nguyên Đán là dịp lễ lớn nhất trong năm của người Việt, đón năm mới theo âm lịch. Người Hà Nội dọn dẹp, trang hoàng nhà cửa, chưng cành đào, " +
                "bày mâm ngũ quả và gói bánh chưng — chiếc bánh vuông tượng trưng cho đất, gắn với truyền thuyết Lang Liêu thời Hùng Vương. " +
                "Đêm giao thừa cả nhà quây quần; sáng mùng Một, người “xông đất” đầu tiên được tin là mang may mắn cho cả năm. Trẻ em được mừng tuổi bằng phong bao lì xì đỏ. " +
                "Trước Tết, chợ hoa Hàng Lược và chợ hoa Quảng An tấp nập người mua hoa.",
                "https://vi.wikipedia.org/wiki/Tết_Nguyên_Đán"),
            new(C, "Tết Nguyên Đán – Lunar New Year", "en",
                "How do Hanoians celebrate Tet, the Lunar New Year?",
                "Tet, Lunar New Year, Tet Nguyen Dan, banh chung, Lang Lieu, peach blossom, five-fruit tray, New Year's Eve, first-footing, lucky money, flower market",
                "Tết is the biggest celebration of the Vietnamese year, welcoming the lunar new year. Hanoians clean and decorate their homes, display peach blossom branches, " +
                "arrange a five-fruit tray and wrap bánh chưng, the square sticky-rice cake that stands for the earth, from the legend of Prince Lang Liêu in the Hùng Kings' era. " +
                "Families gather on New Year's Eve; on the first morning, the first visitor to step into the house is believed to bring luck for the whole year. " +
                "Children receive lucky money in red envelopes. Before Tết, the flower markets at Hàng Lược and Quảng An are packed.",
                "https://en.wikipedia.org/wiki/Tết"),

            new(C, "Ông đồ – Xin chữ ngày Tết", "vi",
                "Tục xin chữ ông đồ ngày Tết ở Hà Nội",
                "xin chữ, ông đồ, thư pháp, chữ Hán, chữ Nôm, Tết, Văn Miếu, Vũ Đình Liên, chữ Phúc, chữ Tâm",
                "Mỗi dịp Tết, người Hà Nội có tục xin chữ: tìm đến các ông đồ ngồi viết thư pháp để xin một chữ đẹp như Phúc, Lộc, Thọ, Tâm, An, mang về treo trong nhà, " +
                "gửi gắm mong ước cho năm mới. Hình ảnh ông đồ già bên mực tàu giấy đỏ đã đi vào bài thơ nổi tiếng “Ông đồ” của Vũ Đình Liên. " +
                "Ngày nay, phố ông đồ thường được tổ chức quanh Văn Miếu – Quốc Tử Giám, với cả chữ Hán, chữ Nôm và thư pháp chữ quốc ngữ.",
                "https://vi.wikipedia.org/wiki/Ông_đồ"),
            new(C, "Ông đồ – Xin chữ ngày Tết", "en",
                "What is the Tet custom of asking calligraphers for a word?",
                "calligraphy, ong do, asking for calligraphy, xin chu, Tet, Temple of Literature, Chinese characters, Nom script, Vu Dinh Lien",
                "At Tết, Hanoians keep the custom of “asking for a word”: they visit an ông đồ, a traditional calligrapher, to have a single auspicious character painted, " +
                "such as Phúc (blessing), Lộc (prosperity), Thọ (longevity) or Tâm (heart), and hang it at home as a wish for the year. " +
                "The old calligrapher with his ink and red paper is immortalised in Vũ Đình Liên's famous poem “Ông đồ”. " +
                "Today a calligraphy street is usually set up around the Temple of Literature, offering Chinese characters, Nôm script and Vietnamese-alphabet calligraphy.",
                "https://vi.wikipedia.org/wiki/Ông_đồ"),

            new(C, "Hoa đào Nhật Tân – Nhat Tan peach blossoms", "vi",
                "Hoa đào Nhật Tân có gì đặc biệt? Đi vườn đào dịp Tết",
                "đào Nhật Tân, hoa đào, làng Nhật Tân, vườn đào, đào bích, Tết, Hồ Tây",
                "Làng Nhật Tân bên Hồ Tây nổi tiếng với nghề trồng đào từ lâu đời. Đào Nhật Tân, nhất là đào bích sắc hồng thắm, cánh kép, là loài hoa không thể thiếu " +
                "trong ngày Tết của người Hà Nội. Những tuần trước Tết, các vườn đào ven đê nở rộ, người dân vào chọn cành, chụp ảnh, " +
                "và từng chiếc xe máy chở cành đào len lỏi khắp phố. Nếu đến Hà Nội dịp cận Tết, ghé vườn đào Nhật Tân là trải nghiệm rất đáng nhớ.",
                "https://vi.wikipedia.org/wiki/Nhật_Tân"),
            new(C, "Hoa đào Nhật Tân – Nhat Tan peach blossoms", "en",
                "What is special about Nhat Tan peach blossoms at Tet?",
                "Nhat Tan peach blossom, peach blossoms, Nhat Tan village, peach gardens, Tet flowers, West Lake",
                "Nhật Tân village by West Lake has grown peach trees for generations. Its deep-pink, double-petalled peach blossom is a must-have for Hanoian homes at Tết. " +
                "In the weeks before the new year the gardens along the dyke burst into bloom; people come to pick branches and take photos, " +
                "and motorbikes carrying whole peach trees weave through the city. If you are in Hanoi just before Tết, a walk through the Nhật Tân gardens is unforgettable.",
                "https://vi.wikipedia.org/wiki/Nhật_Tân"),

            // ── Văn hoá: làng nghề ──────────────────────────────────────────────
            new(C, "Làng gốm Bát Tràng – Bat Trang pottery village", "vi",
                "Làng gốm Bát Tràng có gì? Tự tay làm gốm",
                "Bát Tràng, làng gốm Bát Tràng, gốm sứ, Bat Trang pottery, làm gốm, chợ gốm, sông Hồng, làng nghề",
                "Bát Tràng là làng gốm nổi tiếng bên bờ sông Hồng, cách trung tâm Hà Nội khoảng 15 km. Nghề gốm ở đây có từ hàng trăm năm trước; " +
                "đồ gốm Bát Tràng từng theo thuyền buôn đi nhiều nơi và có mặt trong các cung điện, đền chùa. " +
                "Đến làng, bạn có thể dạo chợ gốm, xem thợ làm men, nung lò, và tự tay nặn một chiếc bình trên bàn xoay rồi vẽ trang trí mang về làm kỷ niệm.",
                "https://vi.wikipedia.org/wiki/Bát_Tràng"),
            new(C, "Làng gốm Bát Tràng – Bat Trang pottery village", "en",
                "What can I do at Bat Trang pottery village?",
                "Bat Trang, Bát Tràng, pottery village, ceramics, make your own pottery, pottery market, Red River, craft village",
                "Bát Tràng is a famous pottery village on the Red River, about 15 km from central Hanoi. Potters have worked here for centuries, " +
                "and Bát Tràng ware travelled far on trading boats and graced palaces, temples and pagodas. " +
                "In the village you can browse the ceramics market, watch glazing and firing, and shape your own vase on a wheel, then paint it to take home.",
                "https://en.wikipedia.org/wiki/Bát_Tràng"),

            new(C, "Làng lụa Vạn Phúc – Van Phuc silk village", "vi",
                "Làng lụa Vạn Phúc Hà Đông có gì đặc biệt?",
                "Vạn Phúc, lụa Vạn Phúc, làng lụa Hà Đông, lụa vân, dệt lụa, Van Phuc silk, khung cửi",
                "Vạn Phúc ở Hà Đông là làng dệt lụa lâu đời nổi tiếng nhất Hà Nội. Lụa Vạn Phúc mềm, mỏng, bóng nhẹ; nổi bật nhất là lụa vân " +
                "với hoa văn chìm dệt ngay trên mặt vải. Dọc con đường vào làng là hàng trăm cửa hàng bán lụa, khăn, áo dài và quà lưu niệm; " +
                "bạn còn có thể ghé các xưởng để nghe tiếng khung cửi và xem người thợ dệt.",
                "https://vi.wikipedia.org/wiki/Vạn_Phúc_(làng)"),
            new(C, "Làng lụa Vạn Phúc – Van Phuc silk village", "en",
                "What is special about Van Phuc silk village in Ha Dong?",
                "Van Phuc silk village, Vạn Phúc, Ha Dong silk, van silk, silk weaving, looms, ao dai fabric",
                "Vạn Phúc in Hà Đông is Hanoi's most famous long-established silk-weaving village. Its silk is soft, fine and gently lustrous; " +
                "the speciality is lụa vân, silk with a subtle pattern woven into the fabric itself. The road into the village is lined with shops selling silk, scarves, " +
                "áo dài and souvenirs, and you can visit workshops to hear the looms and watch the weavers.",
                "https://en.wikipedia.org/wiki/Vạn_Phúc"),

            new(C, "Làng đúc đồng Ngũ Xã – Ngu Xa bronze casting village", "vi",
                "Làng đúc đồng Ngũ Xã có lịch sử thế nào? Tượng Phật đồng chùa Thần Quang",
                "Ngũ Xã, đúc đồng, làng đúc đồng Ngũ Xã, hồ Trúc Bạch, chùa Thần Quang, chùa Ngũ Xã, tượng A Di Đà, phở cuốn",
                "Ngũ Xã là khu phố bên hồ Trúc Bạch, nơi thợ đúc đồng từ năm làng nghề ở trấn Kinh Bắc xưa kéo về lập nghiệp, nên có tên “Ngũ Xã” — năm làng. " +
                "Thợ Ngũ Xã nổi tiếng với chuông, tượng và đồ thờ bằng đồng; pho tượng Huyền Thiên Trấn Vũ ở đền Quán Thánh cũng do họ đúc. " +
                "Chùa Thần Quang trong phố còn giữ pho tượng Phật A Di Đà bằng đồng rất lớn do chính thợ Ngũ Xã đúc vào giữa thế kỷ 20. " +
                "Ngày nay Ngũ Xã còn nổi tiếng với phở cuốn, phở chiên phồng.",
                "https://vi.wikipedia.org/wiki/Ngũ_Xã"),
            new(C, "Làng đúc đồng Ngũ Xã – Ngu Xa bronze casting village", "en",
                "What is the history of Ngu Xa bronze casting village?",
                "Ngu Xa, Ngũ Xã, bronze casting, Truc Bach Lake, Than Quang pagoda, bronze Buddha statue, Amitabha, pho cuon",
                "Ngũ Xã is a neighbourhood by Trúc Bạch Lake, settled by bronze casters from five craft villages of old Kinh Bắc, hence its name, “five villages”. " +
                "Its artisans were famous for bells, statues and ritual objects; they also cast the great Trấn Vũ statue at Quán Thánh Temple. " +
                "Thần Quang pagoda in the neighbourhood still keeps a huge bronze Amitabha Buddha cast by local craftsmen in the mid-20th century. " +
                "Today Ngũ Xã is also known for phở cuốn rolls and puffed fried phở.",
                "https://vi.wikipedia.org/wiki/Ngũ_Xã"),

            // ── Văn hoá: ẩm thực ────────────────────────────────────────────────
            new(C, "Bia hơi Tạ Hiện – Ta Hien beer corner", "vi",
                "Bia hơi là gì? Phố bia Tạ Hiện ở phố cổ",
                "bia hơi, Tạ Hiện, phố bia Tạ Hiện, beer corner, Lương Ngọc Quyến, ghế nhựa, phố cổ, phố Tây",
                "Bia hơi là loại bia tươi nấu trong ngày, rót thẳng từ thùng ra cốc — rẻ, mát và rất “Hà Nội”. Góc phố Tạ Hiện giao Lương Ngọc Quyến trong khu phố cổ " +
                "là nơi tụ tập đông vui bậc nhất: người Hà Nội và du khách ngồi ghế nhựa thấp bên vỉa hè, nhâm nhi bia hơi với lạc rang, nem chua. " +
                "Buổi tối, nhất là cuối tuần, phố rất đông và ồn ào — nhớ giữ đồ cẩn thận nhé.",
                "https://vi.wikipedia.org/wiki/Bia_hơi"),
            new(C, "Bia hơi Tạ Hiện – Ta Hien beer corner", "en",
                "What is bia hoi? The Ta Hien beer street",
                "bia hoi, fresh beer, Ta Hien, beer corner, beer street, Luong Ngoc Quyen, plastic stools, Old Quarter",
                "Bia hơi is fresh draught beer brewed the same day and poured straight from the keg: cheap, cold and very Hanoi. " +
                "The corner of Tạ Hiện and Lương Ngọc Quyến streets in the Old Quarter is the liveliest spot, where locals and travellers sit on low plastic stools on the pavement " +
                "with a glass of bia hơi, roasted peanuts and nem chua. Evenings, especially weekends, are packed and loud, so keep an eye on your belongings.",
                "https://en.wikipedia.org/wiki/Bia_hơi"),

            new(C, "Bánh cuốn Thanh Trì", "vi",
                "Bánh cuốn Thanh Trì khác bánh cuốn thường thế nào?",
                "bánh cuốn Thanh Trì, bánh cuốn, Thanh Trì, chả lụa, hành phi, món ăn sáng Hà Nội",
                "Bánh cuốn Thanh Trì là đặc sản của làng Thanh Trì ở phía nam Hà Nội. Khác với bánh cuốn nhân thịt, bánh cuốn Thanh Trì là những lá bánh tráng mỏng như giấy, " +
                "mềm và dai, không có nhân, rắc hành phi thơm. Bánh ăn cùng chả lụa và nước chấm pha nhạt, chua ngọt vừa phải. " +
                "Ngày trước, các bà các chị gánh bánh từ làng vào phố bán từ sáng sớm.",
                "https://vi.wikipedia.org/wiki/Bánh_cuốn"),
            new(C, "Bánh cuốn Thanh Trì", "en",
                "What makes Thanh Tri banh cuon different?",
                "banh cuon Thanh Tri, banh cuon, steamed rice rolls, Thanh Tri, cha lua, fried shallots, Hanoi breakfast",
                "Bánh cuốn Thanh Trì is the speciality of Thanh Trì village in southern Hanoi. Unlike the usual rolls filled with pork, these are paper-thin, soft, " +
                "slightly chewy rice sheets with no filling, sprinkled with fragrant fried shallots. They are eaten with chả lụa pork sausage and a light sweet-and-sour dipping sauce. " +
                "Women used to carry them from the village into town on shoulder poles at dawn.",
                "https://en.wikipedia.org/wiki/Bánh_cuốn"),

            new(C, "Bánh tôm Hồ Tây – West Lake shrimp cakes", "vi",
                "Bánh tôm Hồ Tây làm thế nào? Ăn ở đâu?",
                "bánh tôm Hồ Tây, bánh tôm, Hồ Tây, khoai lang, tôm, đồ chiên, quà vặt Hà Nội",
                "Bánh tôm Hồ Tây là món quà vặt gắn với Hồ Tây: bột mì trộn khoai lang thái sợi, đặt lên trên vài con tôm rồi chiên vàng giòn. " +
                "Bánh ăn kèm rau sống, đu đủ xanh ngâm chua và nước chấm chua ngọt. Ngồi ven hồ ăn bánh tôm nóng giòn, ngắm hoàng hôn trên mặt nước " +
                "là thú vui quen thuộc của người Hà Nội.",
                "https://vi.wikipedia.org/wiki/Bánh_tôm_Hồ_Tây"),
            new(C, "Bánh tôm Hồ Tây – West Lake shrimp cakes", "en",
                "What are West Lake shrimp cakes (banh tom Ho Tay)?",
                "banh tom Ho Tay, West Lake shrimp cakes, shrimp fritters, sweet potato, West Lake, Hanoi snacks",
                "Bánh tôm Hồ Tây is the snack of West Lake: wheat batter mixed with shredded sweet potato, topped with a few shrimp and fried until golden and crisp. " +
                "It comes with fresh herbs, pickled green papaya and a sweet-and-sour dipping sauce. Eating hot shrimp cakes by the water while the sun sets over the lake " +
                "is a classic Hanoi pleasure.",
                "https://vi.wikipedia.org/wiki/Bánh_tôm_Hồ_Tây"),

            new(C, "Bún riêu cua – Crab noodle soup", "vi",
                "Bún riêu cua Hà Nội nấu thế nào?",
                "bún riêu, bún riêu cua, cua đồng, riêu cua, cà chua, đậu phụ, giấm bỗng, món bún Hà Nội",
                "Bún riêu cua là món bún quen thuộc của người Hà Nội. Riêu làm từ cua đồng giã nhỏ, lọc lấy nước, đun cho gạch cua đóng thành từng mảng nổi lên; " +
                "nước dùng có cà chua cho vị chua thanh, thêm đậu phụ rán. Ăn kèm rau sống, chút mắm tôm và giấm bỗng hoặc me cho dậy vị.",
                "https://vi.wikipedia.org/wiki/Bún_riêu"),
            new(C, "Bún riêu cua – Crab noodle soup", "en",
                "What is bun rieu cua, Hanoi crab noodle soup?",
                "bun rieu, bun rieu cua, crab noodle soup, paddy crab, tomato broth, tofu, Hanoi noodles",
                "Bún riêu cua is a Hanoi favourite. The riêu is made from tiny paddy crabs pounded and strained, then simmered until the crab curd floats up in soft clumps; " +
                "tomatoes give the broth a gentle sourness, and fried tofu is added. It comes with fresh herbs, a touch of shrimp paste and fermented rice vinegar or tamarind.",
                "https://en.wikipedia.org/wiki/Bún_riêu"),

            new(C, "Bún đậu mắm tôm", "vi",
                "Bún đậu mắm tôm gồm những gì? Cách ăn",
                "bún đậu mắm tôm, bún đậu, đậu phụ rán, mắm tôm, chả cốm, món ăn dân dã Hà Nội",
                "Bún đậu mắm tôm là món ăn dân dã của Hà Nội: bún lá ép thành miếng, đậu phụ rán vàng giòn, chấm mắm tôm đánh cùng chanh, ớt, chút đường cho sủi bọt. " +
                "Mẹt bún đậu đầy đủ còn có chả cốm, thịt luộc, nem rán, dồi và rau kinh giới, tía tô. Mắm tôm mùi khá nồng — nếu chưa quen, bạn có thể xin nước mắm thay.",
                "https://vi.wikipedia.org/wiki/Bún_đậu_mắm_tôm"),
            new(C, "Bún đậu mắm tôm", "en",
                "What is bun dau mam tom and how do you eat it?",
                "bun dau mam tom, tofu and noodles, fried tofu, shrimp paste, cha com, Hanoi street food",
                "Bún đậu mắm tôm is a down-to-earth Hanoi dish: pressed rice-vermicelli squares and golden fried tofu, dipped in shrimp paste whisked with lime, chilli " +
                "and a little sugar until it foams. A full tray adds green-rice pork patties, boiled pork, spring rolls, sausage and herbs like perilla and Vietnamese balm. " +
                "Shrimp paste is pungent; if it's not for you, ask for fish sauce instead.",
                "https://en.wikipedia.org/wiki/Bún_đậu_mắm_tôm"),

            new(C, "Chè Hà Nội – Hanoi sweet soups", "vi",
                "Chè Hà Nội có những loại nào?",
                "chè Hà Nội, chè đỗ đen, chè đỗ xanh, chè bưởi, chè sen long nhãn, chè bà cốt, chè con ong, chè thập cẩm, món ngọt",
                "Chè là món ngọt quen thuộc của người Hà Nội, có món ăn nóng, có món ăn với đá. Mùa hè có chè đỗ đen, chè đỗ xanh, chè thập cẩm mát lạnh; " +
                "mùa đông có chè bà cốt, chè con ong ăn nóng. Nổi tiếng nhất là chè bưởi với cùi bưởi giòn sần sật, và chè sen long nhãn thanh mát. " +
                "Nhiều hàng chè trong phố cổ đã bán qua mấy thế hệ.",
                "https://vi.wikipedia.org/wiki/Chè_(món_ăn)"),
            new(C, "Chè Hà Nội – Hanoi sweet soups", "en",
                "What kinds of che (sweet soup) are there in Hanoi?",
                "che, Vietnamese sweet soup, Hanoi desserts, black bean che, mung bean che, pomelo che, lotus seed longan che, che ba cot",
                "Chè, sweet soups and puddings, are a Hanoi favourite, some served hot and some over ice. Summer brings black-bean, mung-bean and mixed chè over crushed ice; " +
                "winter brings warm chè bà cốt with sticky rice and ginger, and chè con ong. Best known are pomelo chè with crunchy pomelo pith, and the delicate lotus-seed and longan chè. " +
                "Many chè stalls in the Old Quarter have been run by the same family for generations.",
                "https://en.wikipedia.org/wiki/Chè"),

            new(C, "Xôi xéo – Sticky rice with mung bean", "vi",
                "Xôi xéo Hà Nội là gì?",
                "xôi xéo, xôi, đỗ xanh, hành phi, nghệ, ăn sáng Hà Nội, lá chuối",
                "Xôi xéo là món quà sáng giản dị mà rất Hà Nội: xôi nếp nhuộm nghệ vàng óng, phủ lớp đỗ xanh đồ chín nắm chặt rồi thái thành lát mỏng, " +
                "thêm hành phi giòn và chút mỡ nước. Gói xôi xéo nóng hổi trong lá chuối là bữa sáng no lâu của nhiều người lao động Hà Nội.",
                "https://vi.wikipedia.org/wiki/Xôi_xéo"),
            new(C, "Xôi xéo – Sticky rice with mung bean", "en",
                "What is xoi xeo, Hanoi sticky rice?",
                "xoi xeo, sticky rice, mung bean, fried shallots, turmeric, Hanoi breakfast, banana leaf",
                "Xôi xéo is a humble but very Hanoian breakfast: golden turmeric sticky rice topped with thin slices of pressed steamed mung bean, " +
                "crispy fried shallots and a drizzle of fat. Wrapped warm in a banana leaf, it keeps many Hanoi workers going all morning.",
                "https://vi.wikipedia.org/wiki/Xôi_xéo"),

            new(C, "Cốm làng Vòng – Vong village green rice", "vi",
                "Cốm làng Vòng là gì? Ăn cốm mùa thu",
                "cốm, cốm làng Vòng, làng Vòng, lúa non, mùa thu Hà Nội, lá sen, hồng cốm, chè cốm, chả cốm",
                "Cốm là thức quà mùa thu của Hà Nội, nổi tiếng nhất là cốm làng Vòng. Cốm làm từ lúa nếp non, rang rồi giã nhiều lần cho dẹt, có màu xanh non và hương thơm của lúa mới. " +
                "Người bán xưa gói cốm bằng lá sen, buộc lạt rơm. Cốm ăn ngon nhất với chuối chín, hay làm chè cốm, bánh cốm, chả cốm. " +
                "Đôi hồng — cốm, một đỏ một xanh, từ lâu là lễ vật trong ngày ăn hỏi của người Hà Nội.",
                "https://vi.wikipedia.org/wiki/Cốm"),
            new(C, "Cốm làng Vòng – Vong village green rice", "en",
                "What is com, the green young rice of Vong village?",
                "com, green rice flakes, young rice, Vong village, autumn in Hanoi, lotus leaf, persimmon, com cake",
                "Cốm, flattened young green rice, is Hanoi's autumn treat, and the most famous comes from Vòng village. Young sticky rice is roasted and pounded many times " +
                "until flat, keeping a fresh green colour and the scent of new rice. Vendors used to wrap it in a lotus leaf tied with straw. " +
                "It is lovely with ripe bananas, or made into cốm sweet soup, cốm cakes and cốm pork patties. Red persimmons and green cốm have long been an engagement gift in Hanoi.",
                "https://vi.wikipedia.org/wiki/Cốm"),

            new(C, "Văn hoá ăn vỉa hè – Street food etiquette", "vi",
                "Ăn vỉa hè ở Hà Nội cần biết gì?",
                "ăn vỉa hè, street food, văn hoá ẩm thực đường phố, ghế nhựa, gọi món, trả tiền, quán vỉa hè",
                "Ăn vỉa hè là một phần của đời sống Hà Nội. Vài mẹo nhỏ: ngồi ghế nhựa thấp, chỉ món hoặc nói tên món là chủ quán hiểu; quán thường chỉ bán một hai món, " +
                "nên cứ gọi món đặc trưng. Thường ăn xong mới trả tiền; nếu không thấy bảng giá, bạn có thể hỏi trước cho yên tâm. " +
                "Nhiều quán ngon chỉ bán trong một khung giờ — phở, bún buổi sáng, quà vặt buổi chiều — hết là dọn.",
                "https://vi.wikipedia.org/wiki/Ẩm_thực_Hà_Nội"),
            new(C, "Văn hoá ăn vỉa hè – Street food etiquette", "en",
                "What should I know about eating street food in Hanoi?",
                "street food etiquette, Hanoi street food, plastic stools, ordering, paying, sidewalk eateries, food tips",
                "Eating on the pavement is part of daily life in Hanoi. A few tips: sit on the low plastic stools and just point or say the dish name; " +
                "most stalls sell only one or two dishes, so order their speciality. You usually pay after eating; if there is no price board, it's fine to ask first. " +
                "Many of the best stalls open only for a few hours, phở and noodles in the morning, snacks in the afternoon, and close when they sell out.",
                "https://en.wikipedia.org/wiki/Vietnamese_cuisine"),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"""
                UPDATE hanoi_knowledge SET is_active = false
                WHERE category IN ('history', 'culture') AND topic NOT IN ({string.Join(", ", KeepTopics.Select(Q))});
                """);

            foreach (var s in Stories)
                migrationBuilder.Sql($"""
                    INSERT INTO hanoi_knowledge (id, category, topic, question, answer, keywords, language, source, is_active, created_at)
                    VALUES ('{Guid.CreateVersion7()}', {Q(s.Category)}, {Q(s.Topic)}, {Q(s.Question)}, {Q(s.Answer)},
                            {Q(s.Keywords)}, {Q(s.Language)}, {Q(s.Source)}, true, now());
                    """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            var topics = string.Join(", ", Stories.Select(s => s.Topic).Distinct().Select(Q));
            migrationBuilder.Sql($"DELETE FROM hanoi_knowledge WHERE topic IN ({topics});");
            migrationBuilder.Sql("UPDATE hanoi_knowledge SET is_active = true WHERE category IN ('history', 'culture');");
        }

        /// <summary>Chuỗi SQL literal ('' thay cho ').</summary>
        private static string Q(string value) => $"'{value.Replace("'", "''")}'";
    }
}
