using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <summary>
    /// Viết lại câu chuyện chạm mũ / áo (AccessoryQuickController đọc thẳng KB): bản cũ từ
    /// scripts/insert_accessories_v329e.sql dài ~150 từ, kèm dòng "Nguồn: …" và sai kiến thức
    /// (áo tứ thân "không có tay áo", "the = coton dệt thô", nón "ba tầng vành" dệt "lá tầm vông").
    /// Bản mới ~80 từ, chỉ kiến thức phổ biến; nguồn để ở cột source. Chỉ UPDATE dữ liệu, không đổi
    /// schema ⇒ không có BuildTargetModel. Down không khôi phục bản sai.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261016000000_ShortenAccessoryStories")]
    public partial class ShortenAccessoryStories : Migration
    {
        private const string Hat = "Nón ba tầm Bắc Bộ three-tier conical hat";
        private const string Dress = "Áo tứ thân Bắc Bộ four-panel traditional dress";

        private static readonly (string Topic, string Language, string Answer)[] Stories =
        {
            (Hat, "vi",
                "Nón quai thao, còn gọi là nón ba tầm, là chiếc nón to vành, mặt phẳng của phụ nữ Bắc Bộ xưa. " +
                "Nón được khâu bằng lá trên khung tre, hai bên buông dải quai thao bằng lụa có tua. " +
                "Ngày trước các cô gái đội nón quai thao khi đi hội, đi lễ chùa; ngày nay nó gắn liền với các liền chị Quan họ Bắc Ninh, luôn đi cùng áo tứ thân. " +
                "Muốn ngắm tận mắt, bạn ghé hội Lim vào mùa xuân nhé!"),
            (Hat, "en",
                "The nón quai thao, also called nón ba tầm, is the wide, flat-topped hat of northern Vietnamese women of old. " +
                "It is stitched from leaves over a bamboo frame, with long silk tasselled straps, the quai thao, hanging on both sides. " +
                "Girls once wore it to village festivals and pagoda visits; today it is the signature of the Quan họ singers of Bắc Ninh, always paired with the áo tứ thân. " +
                "Catch it in person at the Lim Festival in spring!"),
            (Dress, "vi",
                "Áo tứ thân là trang phục quen thuộc của phụ nữ Bắc Bộ xưa. " +
                "Áo may từ bốn vạt vải: hai vạt sau khâu liền ở sống lưng, hai vạt trước để buông rồi thắt lại trước bụng, tay áo hẹp. " +
                "Bên trong mặc yếm, ngang eo thắt dải lụa, bên dưới là váy. " +
                "Ngày thường áo màu nâu, đen giản dị; ngày hội thì rực rỡ hơn. " +
                "Hôm nay bạn vẫn gặp áo tứ thân trong mỗi canh hát Quan họ, và trên chính Nàng Tấm đây!"),
            (Dress, "en",
                "The áo tứ thân, the four-panel dress, was everyday wear for northern Vietnamese women of old. " +
                "It is sewn from four panels: the two back panels are joined down the spine, while the two front panels hang loose and are tied together at the waist; the sleeves are narrow. " +
                "Underneath goes a yếm bodice, with a silk sash at the waist and a skirt below. " +
                "Everyday dresses were plain brown or black, festival ones much brighter. " +
                "You can still see it at every Quan họ performance, and on Nàng Tấm herself!"),
        };

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var (topic, language, answer) in Stories)
                migrationBuilder.Sql($"""
                    UPDATE hanoi_knowledge SET answer = '{answer.Replace("'", "''")}'
                    WHERE topic = '{topic}' AND language = '{language}';
                    """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không khôi phục nội dung cũ (dài và sai kiến thức).
        }
    }
}
