using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Đợt 6 quán ăn (10/2026): +3 quán phố cổ — bún chả 74 Hàng Quạt, mì vằn thắn Phương Béo, phở đêm 54 Hàng Chiếu.
    /// Cùng quy trình MoreFoodBatch4. Loại: chim quay 80 Hàng Buồm (không có trên Maps), mì vằn thắn Bình Tây (nguồn là tin
    /// xử phạt vệ sinh), bún ngan Dũng Huyền + phở xào Thanh Béo (nguồn chỉ 1 dòng liệt kê), xôi bà Thảo, phở bà Tựu, bún riêu
    /// bà Điếc (đoạn trích không khớp). Toạ độ + giờ từ Google Maps 29/10/2026.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261029020000_MoreFoodBatch6")]
    public partial class MoreFoodBatch6 : Migration
    {
        private sealed record Place(string Name, string Address, string Source, string Aliases,
            double Lat, double Lon, string Hours,
            string KeywordsVi, string QuestionVi, string AnswerVi,
            string KeywordsEn, string QuestionEn, string AnswerEn);

        private static readonly Place[] Places =
        {
            new("Bún chả 74 Hàng Quạt", "ngõ 74 Hàng Quạt", "https://vietnamnet.vn/5-quan-bun-cha-noi-tieng-bac-nhat-phuong-hoan-kiem-khach-tay-khach-ta-dong-kin-2548324.html", "Bún chả ngõ 74 Hàng Quạt", 21.0325441, 105.8488354, "Mo,Tu,We,Th,Fr,Sa,Su 09:00-21:00",
                "Bún chả 74 Hàng Quạt, bún chả, chả nướng, Hàng Quạt, phố cổ, ăn trưa",
                "Ăn bún chả trong phố cổ? Bún chả 74 Hàng Quạt",
                "Bún chả ở ngõ 74 Hàng Quạt nướng cả chả miếng lẫn chả viên hai lửa: lần đầu chín sơ, lần sau vàng ruộm, hơi sém cho thơm. Chả miếng làm từ thịt nửa nạc nửa mỡ nên mềm, không khô, ít ngấy. Quán đông nhất khoảng 11h30–13h. Mở 9h–21h.",
                "Bun Cha 74 Hang Quat, bun cha, grilled pork, Hang Quat, Old Quarter, lunch",
                "Where can I eat bun cha in the Old Quarter? Bun Cha 74 Hang Quat",
                "The bún chả shop in alley 74 Hàng Quạt grills both its pork slices and patties twice: first to cook through, then until golden and slightly charred for aroma. The slices use half-lean, half-fat pork, so they stay tender and not too rich. Busiest around 11:30–13:00. Open 9:00–21:00."),
            new("Mì vằn thắn Phương Béo", "9 Hàng Chiếu", "https://vnexpress.net/quan-mi-van-than-o-pho-co-ha-noi-dong-cua-hai-gio-moi-nam-5006068.html", "Phương Béo Mỳ Vằn Thắn, Mỳ vằn thắn Phương Béo", 21.037225, 105.8519701, "Mo,Tu,We,Th,Fr,Sa,Su 06:30-23:30",
                "Mì vằn thắn Phương Béo, mì vằn thắn, mỳ vằn thắn, Hàng Chiếu, phố cổ",
                "Ăn mì vằn thắn ở phố cổ? Mì vằn thắn Phương Béo",
                "Mì vằn thắn Phương Béo ở 9 Hàng Chiếu ninh nước dùng mỗi ngày từ khoảng 100 kg xương lợn, 1 kg sá sùng và hơn 10 kg tôm, thêm vỏ tôm cho thơm và ngọt tự nhiên. Theo bà Phương, mì vằn thắn kiểu Hà Nội có nước dùng thanh, trong — khác kiểu mì Hoa ngọt, sánh nhờ cá khô xay. Mở 6h30–23h30.",
                "Mi Van Than Phuong Beo, wonton noodles, Hang Chieu, Old Quarter",
                "Where can I eat wonton noodles in the Old Quarter? Mi Van Than Phuong Beo",
                "Mì vằn thắn Phương Béo at 9 Hàng Chiếu simmers its broth daily from about 100 kg of pork bones, 1 kg of dried sá sùng and over 10 kg of shrimp, adding the shells for aroma and natural sweetness. As Mrs Phương explains, Hanoi-style wonton noodles have a light, clear broth — unlike the sweeter, thicker Chinese style made with ground dried fish. Open 6:30–23:30."),
            new("Phở đêm 54 Hàng Chiếu", "54 Hàng Chiếu", "https://vnexpress.net/quan-pho-dem-dong-kin-khach-o-pho-co-ha-noi-4952915.html", "Quán phở 54 Hàng Chiếu, Phở đêm Hàng Chiếu", 21.0370458, 105.8508398, "Mo,Tu,We,Th,Fr,Sa,Su 22:00-04:00",
                "Phở đêm 54 Hàng Chiếu, phở đêm, phở bò, tái lăn, sốt vang, ăn đêm, Hàng Chiếu, phố cổ",
                "Ăn phở sau 22h ở phố cổ? Phở đêm 54 Hàng Chiếu",
                "Phở đêm 54 Hàng Chiếu chỉ mở từ khoảng 22h tới gần sáng, khách thường đã chờ sẵn trước giờ mở. Quán nổi tiếng với tái lăn và sốt vang nóng; thực đơn có tái lăn, lõi, nạm, sốt vang, thịt chín. Thịt lõi mỗi tối chỉ đủ khoảng 10 bát, đến sau 23h thường hết.",
                "Pho Dem 54 Hang Chieu, late-night pho, beef pho, stir-fried beef pho, beef stew pho, late night, Hang Chieu, Old Quarter",
                "Where can I eat pho after 10 p.m. in the Old Quarter? Pho Dem 54 Hang Chieu",
                "Phở đêm 54 Hàng Chiếu opens only from about 22:00 until near dawn, and people are often already waiting. It is known for tái lăn (beef seared in the wok) and hot wine-stewed beef; the menu also has lean cut, flank and well-done beef. The prized lean cut runs to only about 10 bowls a night, so it is usually gone after 23:00."),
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
