using Application.Services;

namespace Application.Tests.Services;

public class SourceMentionsTests
{
    [Theory]
    // Dữ liệu thật (CuratedHanoiFood, MoreFoodBatch4): model đọc nguyên "Michelin Bib Gourmand from 2023 to 2026".
    [InlineData(
        "Phở Gia Truyền ở 49 Bát Đàn là quán phở bò kiểu Bắc nổi tiếng nhất phố cổ, được Michelin xếp hạng Bib Gourmand liên tục từ 2023 đến 2026. Quán chỉ có ba lựa chọn: tái, tái nạm, chín. Khách xếp hàng, gọi món, trả tiền rồi tự bưng bát về chỗ — Michelin gọi là quán “đáng để xếp hàng”.",
        "Phở Gia Truyền ở 49 Bát Đàn là quán phở bò kiểu Bắc nổi tiếng nhất phố cổ. Quán chỉ có ba lựa chọn: tái, tái nạm, chín. Khách xếp hàng, gọi món, trả tiền rồi tự bưng bát về chỗ.")]
    [InlineData(
        "Phở Gia Truyền at 49 Bát Đàn is the Old Quarter's most famous northern-style beef pho, a Michelin Bib Gourmand every year from 2023 to 2026. You queue, order, pay and carry your own bowl to a table; Michelin calls it worth queueing for.",
        "Phở Gia Truyền at 49 Bát Đàn is the Old Quarter's most famous northern-style beef pho. You queue, order, pay and carry your own bowl to a table.")]
    [InlineData(
        "Mammom ở 23 Phan Đình Phùng là nhà hàng món Việt ba miền. Mở tháng 6/2024, nhà hàng được Michelin Guide 2026 trao Bib Gourmand (món ngon, giá hợp lý). Mở trưa 11h–14h.",
        "Mammom ở 23 Phan Đình Phùng là nhà hàng món Việt ba miền. Mở tháng 6/2024. Mở trưa 11h–14h.")]
    [InlineData("Michelin Bib Gourmand 2025. Bún chả nướng than.", "Bún chả nướng than.")]
    [InlineData("Phở bò tái lăn, mở 6h–10h.", "Phở bò tái lăn, mở 6h–10h.")]
    public void Strip_DropsMichelinClauses_KeepsTheRest(string text, string expected) =>
        SourceMentions.Strip(text).Should().Be(expected);

    [Fact]
    public void StripDishLabel_DropsMichelinTag() =>
        SourceMentions.StripDishLabel("phở bò; michelin; bún chả").Should().Be("phở bò; bún chả");

    [Theory]
    [InlineData("Quán Michelin nào ngon ở phố cổ?", true)]
    [InlineData("bib gourmand hanoi", true)]
    [InlineData("Phở ở đâu ngon?", false)]
    public void AsksMichelin(string message, bool expected) =>
        SourceMentions.AsksMichelin(message).Should().Be(expected);
}
