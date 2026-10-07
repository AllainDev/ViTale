using WebApi.Controllers.Admin;

namespace WebApi.IntegrationTests.Utils;

/// <summary>V29: PageRequest.From chuẩn hoá page/pageSize từ query string.</summary>
public class PageRequestTests
{
    [Theory]
    [InlineData(null, null, 1, 20)]
    [InlineData(0, 999, 1, 20)]      // page âm / pageSize không thuộc allow-list ⇒ fallback mặc định
    [InlineData(3, 50, 3, 50)]
    [InlineData(5, 10, 5, 10)]
    [InlineData(5, 100, 5, 100)]
    [InlineData(-1, 20, 1, 20)]       // page<1 ⇒ 1
    [InlineData(2, 7, 2, 20)]         // pageSize=7 không hợp lệ ⇒ 20
    [InlineData(2, 99999, 2, 20)]    // pageSize quá lớn ⇒ 20
    public void From_clamps_inputs(int? page, int? pageSize, int expectedPage, int expectedPageSize)
    {
        var p = PageRequest.From(page, pageSize);
        Assert.Equal(expectedPage, p.Page);
        Assert.Equal(expectedPageSize, p.PageSize);
    }

    [Fact]
    public void Skip_is_zero_indexed_page_minus_one_times_size()
    {
        Assert.Equal(0, PageRequest.From(1, 20).Skip);
        Assert.Equal(20, PageRequest.From(2, 20).Skip);
        Assert.Equal(40, PageRequest.From(3, 20).Skip);
        Assert.Equal(0, PageRequest.From(1, 50).Skip);
        Assert.Equal(100, PageRequest.From(3, 50).Skip);
    }
}