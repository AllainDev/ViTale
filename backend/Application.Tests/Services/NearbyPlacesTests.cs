using Application.DTOs;
using Application.Services;

namespace Application.Tests.Services;

public class NearbyPlacesTests
{
    private static readonly DateTime Noon = new(2026, 10, 14, 12, 0, 0); // thứ Tư

    private static HanoiKnowledgeChunk Place(string topic, string answer, double lat, double lon, string? hours = null) =>
        new(topic, "Q", answer, null, "food", null, lat, lon, hours);

    private static readonly HanoiKnowledgeChunk[] Places =
    {
        Place("Phở Thìn – 13 Lò Đúc", "Phở bò tái lăn.", 21.0185, 105.8556),
        Place("Bún chả Hương Liên – 24 Lê Văn Hưu", "Bún chả, nem cua bể.", 21.0179, 105.8537),
        Place("Cà phê Giảng – 39 Nguyễn Hữu Huân", "Cà phê trứng.", 21.0337, 105.8540),
        Place("Chả cá Thăng Long – 21 Đường Thành", "Chả cá Lã Vọng.", 21.0331, 105.8466),
    };

    [Theory]
    [InlineData("Mình đang ở phố Lò Đúc, ăn gì ngon?", "Lò Đúc")]
    [InlineData("quan an gan pho thin", "Phở Thìn")]
    [InlineData("near Nguyen Huu Huan street, where to eat?", "Nguyễn Hữu Huân")]
    [InlineData("Bún bò gần 39 Nguyễn Hữu Huân có quán nào không?", "Nguyễn Hữu Huân")]
    [InlineData("mình ở số 13A phố Lò Đúc", "Lò Đúc")]
    [InlineData("quán gần ngõ 24 Lê Văn Hưu", "Lê Văn Hưu")]
    [InlineData("anything good near 24/2 Le Van Huu?", "Lê Văn Hưu")]
    public void FindMentionedPlace_NeedsLocationCue(string message, string label)
    {
        NearbyPlaces.FindMentionedPlace(message, Places)!.Label.Should().Be(label);
    }

    [Fact]
    public void FindMentionedPlace_DishNameAloneIsNotALocation()
    {
        // "chả cá" là món, không phải "gần phố Chả Cá" ⇒ không có cue thì bỏ qua.
        NearbyPlaces.FindMentionedPlace("Ăn chả cá ở đâu ngon?", Places).Should().BeNull();
    }

    [Fact]
    public void Pick_FiltersByDish_AndSortsByDistance()
    {
        var origin = new NearbyPlaces.Origin("Lò Đúc", 21.0185, 105.8556);

        var result = NearbyPlaces.Pick("Gần đây có quán cà phê nào?", origin, Places, Noon);

        result.DishNotFound.Should().BeFalse();
        result.Items.Should().ContainSingle().Which.Place.Topic.Should().StartWith("Cà phê Giảng");
    }

    [Fact]
    public void Pick_NoDish_ReturnsNearestWithinRadius()
    {
        var origin = new NearbyPlaces.Origin("Lò Đúc", 21.0185, 105.8556);

        var result = NearbyPlaces.Pick("ăn gì gần đây?", origin, Places, Noon);

        // Cả 4 quán trong 2 km ⇒ lấy 3 gần nhất (Chả cá Thăng Long ~1,9 km bị cắt).
        result.Items.Select(n => n.Place.Topic).Should().Equal(
            "Phở Thìn – 13 Lò Đúc", "Bún chả Hương Liên – 24 Lê Văn Hưu", "Cà phê Giảng – 39 Nguyễn Hữu Huân");
        result.Items[0].Meters.Should().BeLessThan(1);
    }

    [Fact]
    public void Pick_DishNotInKb_FallsBackToNearest()
    {
        var origin = new NearbyPlaces.Origin("Lò Đúc", 21.0185, 105.8556);

        var result = NearbyPlaces.Pick("Có quán lẩu nào gần không?", origin, Places, Noon);

        result.DishNotFound.Should().BeTrue();
        result.Items[0].Place.Topic.Should().StartWith("Phở Thìn");
    }

    [Fact]
    public void Pick_PhoDoesNotMatchPhoStreet()
    {
        // "phố" (đường phố) không phải "phở".
        var origin = new NearbyPlaces.Origin("x", 21.0337, 105.8540);

        NearbyPlaces.Pick("ăn gì ở phố này?", origin, Places, Noon).DishNotFound.Should().BeFalse();
    }

    [Fact]
    public void Meters_And_Describe()
    {
        // Lò Đúc → Nguyễn Hữu Huân ≈ 1,7 km.
        var m = NearbyPlaces.Meters(21.0185, 105.8556, 21.0337, 105.8540);
        m.Should().BeInRange(1600, 1800);
        NearbyPlaces.Describe(m, "vi").Should().Be("~1,7 km");
        NearbyPlaces.Describe(340, "vi").Should().Be("~350 m (5 phút đi bộ)");
        NearbyPlaces.Describe(340, "en").Should().Be("~350 m (5 min walk)");
    }

    [Fact]
    public void InHanoi_RejectsFarAwayGps()
    {
        NearbyPlaces.InHanoi(21.0285, 105.8542).Should().BeTrue();
        NearbyPlaces.InHanoi(10.7769, 106.7009).Should().BeFalse(); // TP.HCM
    }

    [Theory]
    [InlineData("ăn gì gần đây", true, true)]
    [InlineData("quan cafe nao gan toi", true, true)]
    [InlineData("where to eat nearby?", true, true)]
    [InlineData("Kể chuyện Hồ Gươm", false, false)]
    public void QueryIntent_FoodAndNearMe(string message, bool food, bool nearMe)
    {
        QueryIntent.IsFood(message).Should().Be(food);
        QueryIntent.IsNearMe(message).Should().Be(nearMe);
    }

    // Bỏ dấu thì "phố cổ" = "pho co", "tham quan" có "quan", "chào" = "chao" ⇒ câu có dấu phải so trên chữ gốc.
    [Theory]
    [InlineData("Từ sân bay Nội Bài vào phố cổ đi thế nào?", false)]
    [InlineData("Đi phố cổ buổi tối nên đi những đâu?", false)]
    [InlineData("Tham quan Văn Miếu mất bao lâu?", false)]
    [InlineData("Xin chào, bạn là ai?", false)]
    [InlineData("Văn Miếu có bao nhiêu bia tiến sĩ?", false)]
    [InlineData("Phố cổ có quán phở nào?", true)]
    [InlineData("phở near Temple of Literature?", true)]
    [InlineData("an pho o dau gan ho guom", true)]
    [InlineData("bun dau mam tom pho co quan nao ngon", true)]
    [InlineData("di pho co buoi toi nen di dau", false)]
    [InlineData("tham quan van mieu mat bao lau", false)]
    public void QueryIntent_IsFood_DiacriticsAware(string message, bool food) =>
        QueryIntent.IsFood(message).Should().Be(food);

    [Fact]
    public void Pick_ClosedPlacesGoLast_WithStatus()
    {
        var origin = new NearbyPlaces.Origin("Lò Đúc", 21.0185, 105.8556);
        var places = new[]
        {
            Place("Phở sáng – 1 Lò Đúc", "Phở.", 21.0185, 105.8556, "Mo-Su 06:00-10:00"),
            Place("Cơm trưa – 2 Lò Đúc", "Cơm.", 21.0190, 105.8556, "Mo-Su 10:30-14:00"),
        };

        var result = NearbyPlaces.Pick("ăn gì?", origin, places, Noon);

        result.Items.Select(n => n.Place.Topic).Should().Equal("Cơm trưa – 2 Lò Đúc", "Phở sáng – 1 Lò Đúc");
        result.Items[0].Hours!.Text.Should().Be("đang mở, đóng lúc 14:00");
        result.Items[1].Hours!.Text.Should().Be("hôm nay đã đóng cửa");
    }

    [Theory]
    [InlineData("Mo-Su 06:00-10:30,17:00-21:30", 12, 0, false, "đang đóng, mở lại lúc 17:00")]
    [InlineData("Mo-Su 06:00-10:30,17:00-21:30", 18, 0, true, "đang mở, đóng lúc 21:30")]
    [InlineData("Mo-Su 18:00-02:00", 1, 30, true, "đang mở, đóng lúc 02:00")]   // ca đêm hôm trước
    [InlineData("Mo-Su 00:00-24:00", 3, 0, true, "mở cả ngày")]
    [InlineData("Mo-Su 07:00-22:00; We off", 12, 0, false, "hôm nay nghỉ")]   // luật sau đè luật trước
    [InlineData("Sa-Tu 07:00-22:00", 12, 0, false, "hôm nay nghỉ")]           // Sa,Su,Mo,Tu — không có We
    [InlineData("Mo,Tu,We,Th,Sa,Su off; Fr 18:00-02:00", 12, 0, false, "hôm nay nghỉ")] // dạng scripts/check_places.py sinh
    public void OpeningHours_At(string spec, int hour, int minute, bool open, string text)
    {
        var status = OpeningHours.At(spec, new DateTime(2026, 10, 14, hour, minute, 0), "vi")!; // thứ Tư
        status.Open.Should().Be(open);
        status.Text.Should().Be(text);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("7h-22h")]
    [InlineData("Mo-Su 25:00-26:00")]
    public void OpeningHours_UnknownOrInvalid_IsNull(string? spec)
    {
        OpeningHours.At(spec, Noon, "vi").Should().BeNull();
    }

    private static HanoiKnowledgeChunk Directory(string topic, double lat, double lon, string dishes) =>
        new(topic, topic.Split(" – ")[0], "Quán ăn.", HanoiKnowledgeChunk.OsmSource, "food", null, lat, lon, Dishes: dishes);

    [Fact]
    public void Pick_NemNuong_SkipsBunChaWithFriedSpringRolls()
    {
        var origin = new NearbyPlaces.Origin("Lò Đúc", 21.0185, 105.8556);
        var places = Places.Append(Directory("Nem lụi Huế – 10 Phố X", 21.0300, 105.8500, "nem nướng; nem; nướng")).ToList();

        var result = NearbyPlaces.Pick("quán nem nướng gần Lò Đúc", origin, places, Noon);

        result.DishNotFound.Should().BeFalse();
        result.Items.Select(n => n.Place.Topic).Should().Equal("Nem lụi Huế – 10 Phố X");
    }

    [Fact]
    public void Pick_KbPlaceBeforeSlightlyCloserDirectoryPlace()
    {
        var origin = new NearbyPlaces.Origin("Lò Đúc", 21.0185, 105.8556);
        // Quán danh bạ cách ~100 m, Phở Thìn (bài KB) ở ngay origin + 0 m ⇒ dời Phở Thìn ra xa ~250 m cho công bằng.
        var kb = Place("Phở Thìn – 13 Lò Đúc", "Phở bò.", 21.0185 + 0.00225, 105.8556); // ~250 m
        var dir = Directory("Phở Gà – 5 Lò Đúc", 21.0185 + 0.0009, 105.8556, "phở; phở gà");  // ~100 m

        var result = NearbyPlaces.Pick("ăn phở", origin, new[] { dir, kb }, Noon);

        result.Items.Select(n => n.Place.Topic).Should().Equal("Phở Thìn – 13 Lò Đúc", "Phở Gà – 5 Lò Đúc");
    }

    [Fact]
    public void FindMentionedPlace_IgnoresDirectoryNames_ButUsesTheirStreets()
    {
        var places = new[] { Directory("Phở – 12 Kim Mã", 21.0320, 105.8200, "phở") };

        NearbyPlaces.FindMentionedPlace("ăn gì ở phở", places).Should().BeNull("tên quán danh bạ chung chung không làm mốc");
        NearbyPlaces.FindMentionedPlace("ăn gì gần Kim Mã", places)!.Label.Should().Be("Kim Mã");
    }

    [Fact]
    public void FindMentionedPlace_HouseNumber_UsesPlaceWithNearestNumberOnLongStreet()
    {
        // Phố dài: số 2 và số 300 cách nhau ~2 km — "gần 290" phải tính từ đầu phố bên số 300.
        var places = new[]
        {
            Directory("Phở – 2 Nguyễn Chí Thanh", 21.0300, 105.8100, "phở"),
            Directory("Bún – 19 ngõ 120 Nguyễn Chí Thanh", 21.0200, 105.8100, "bún"),
            Directory("Cơm – 300 Nguyễn Chí Thanh", 21.0100, 105.8100, "cơm"),
        };

        NearbyPlaces.FindMentionedPlace("quán gần 290 Nguyễn Chí Thanh", places)!.Lat.Should().Be(21.0100);
        NearbyPlaces.FindMentionedPlace("ở số 5 Nguyễn Chí Thanh", places)!.Lat.Should().Be(21.0300);
        NearbyPlaces.FindMentionedPlace("gần ngõ 118 Nguyễn Chí Thanh", places)!.Lat.Should().Be(21.0200, "\"19 ngõ 120\" nằm ở đầu ngõ 120");
        NearbyPlaces.FindMentionedPlace("ăn gì gần Nguyễn Chí Thanh", places)!.Lat.Should().BeApproximately(21.0200, 1e-9, "không số nhà ⇒ giữa phố");
    }
}
