using Application.Services;
using Xunit;

namespace Application.Tests.Services;

public class QueryIntentEventTests
{
    [Theory]
    [InlineData("Dịp 24/11 Hà Nội có sự kiện gì?")]
    [InlineData("cuối tuần này có triển lãm nào hay không")]
    [InlineData("Xem múa rối nước ở đâu?")]
    [InlineData("tối nay đi xem xiếc được không")]
    [InlineData("Có lễ hội gì ở phố cổ không?")]
    [InlineData("Hà Nội có gì chơi gì vào tối thứ 7?")]
    [InlineData("Nhà hát nào diễn chèo?")]
    [InlineData("su kien ngay van hoa viet nam")]
    [InlineData("What's on in Hanoi this weekend?")]
    [InlineData("Any exhibitions near Hoan Kiem Lake?")]
    [InlineData("Where can I watch a water puppet show?")]
    public void IsEvent_True(string message) => QueryIntent.IsEvent(message).Should().BeTrue();

    [Theory]
    [InlineData("Kể chuyện Hồ Gươm")]
    [InlineData("Ăn phở ở đâu ngon?")]
    [InlineData("Văn Miếu xây năm nào?")]
    [InlineData("Chùa Một Cột mở cửa mấy giờ?")]
    [InlineData("Where can I eat bun cha?")]
    [InlineData("")]
    [InlineData(null)]
    public void IsEvent_False(string? message) => QueryIntent.IsEvent(message).Should().BeFalse();
}
