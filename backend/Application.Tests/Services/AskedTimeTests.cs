using Application.Services;
using Xunit;

namespace Application.Tests.Services;

public class AskedTimeTests
{
    private static readonly DateTime Noon = new(2026, 10, 14, 11, 0, 0); // thứ Tư, 11h trưa

    [Theory]
    [InlineData("11 giờ đêm ăn phở ở phố cổ", 23, 0, 0)]
    [InlineData("23h30 còn quán nào mở", 23, 30, 0)]
    [InlineData("tối nay lúc 9h ăn gì", 21, 0, 0)]
    [InlineData("9 giờ tối ăn bún chả", 21, 0, 0)]
    [InlineData("2 giờ sáng ăn gì ở phố cổ", 2, 0, 1)]   // đã qua ⇒ sáng mai
    [InlineData("2 gio dem an gi", 2, 0, 1)]               // gõ không dấu
    [InlineData("1 giờ trưa ăn gì", 13, 0, 0)]
    [InlineData("ăn gì lúc nửa đêm", 0, 0, 1)]
    [InlineData("where to eat at 11pm", 23, 0, 0)]
    [InlineData("pho at 6:30 am", 6, 30, 1)]
    [InlineData("quán mở lúc 22:00", 22, 0, 0)]
    public void Find_ReadsTimeInQuestion(string message, int hour, int minute, int addDays)
    {
        AskedTime.Find(message, Noon).Should().Be(Noon.Date.AddDays(addDays).AddHours(hour).AddMinutes(minute));
    }

    [Theory]
    [InlineData("ăn phở ở phố cổ")]
    [InlineData("bún chả 74 Hàng Quạt mở mấy giờ")] // số nhà không phải giờ
    [InlineData("cà phê 24h ở Hoàn Kiếm")]          // "24h" = mở cả ngày, không phải 24 giờ
    [InlineData("đi bộ 5 phút tới đâu")]
    public void Find_NoTime_ReturnsNull(string message)
    {
        AskedTime.Find(message, Noon).Should().BeNull();
    }

    [Theory]
    [InlineData("Mo-Su 22:00-04:00", 23, true, "mở vào giờ đó, đóng lúc 04:00")]
    [InlineData("Mo-Su 05:30-13:30,17:00-21:30", 23, false, "giờ đó đã đóng cửa")]
    [InlineData("Mo-Su 05:30-13:30,17:00-21:30", 15, false, "giờ đó đang đóng, mở lúc 17:00")]
    public void OpeningHours_AtAskedTime_SaysAtThatTime(string spec, int hour, bool open, string text)
    {
        var status = OpeningHours.At(spec, Noon.Date.AddHours(hour), "vi", asked: true)!;
        status.Open.Should().Be(open);
        status.Text.Should().Be(text);
    }
}
