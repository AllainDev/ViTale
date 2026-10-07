using System.Text;
using Application.Services;
using Domain.Exceptions;
using FluentAssertions;

namespace Application.Tests.Services;

/// <summary>V3-01: parser CSV nhập mã đã in — hàm thuần.</summary>
public class QrImportCsvParserTests
{
    private const string T1 = "VID-4TP0C-RY7JN-YSMF1-83GME-9FSBV-6YDRCE";

    [Fact]
    public void Strips_bom_and_reads_token_column_with_line_numbers()
    {
        var bytes = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes($"stt,ma_ngan,token,url_trong_qr\r\n1,X,{T1},https://vitale.com.vn/scan#t={T1}\r\n"))
            .ToArray();

        var rows = QrImportCsvParser.Parse(bytes);

        rows.Should().ContainSingle().Which.Should().Be(new QrCsvRow(2, T1));
    }

    [Fact]
    public void Detects_semicolon_skips_blank_lines_and_uppercases()
    {
        var rows = QrImportCsvParser.Parse($"token;note\n\n{T1.ToLowerInvariant()};a\n   \n\"{T1}\";b\n");

        rows.Should().Equal(new QrCsvRow(3, T1), new QrCsvRow(5, T1));
    }

    [Fact]
    public void Falls_back_to_url_column_and_takes_part_after_hash_t()
    {
        var rows = QrImportCsvParser.Parse($"stt,url_trong_qr\n1,https://vitale.com.vn/scan#t={T1}\n2,https://vitale.com.vn/scan\n");

        rows.Should().Equal(new QrCsvRow(2, T1), new QrCsvRow(3, ""));
    }

    [Fact]
    public void Missing_token_column_is_invalid()
    {
        var act = () => QrImportCsvParser.Parse("stt,ma_ngan\n1,X\n");

        act.Should().Throw<AppException>().Which.Code.Should().Be("IMPORT_FILE_INVALID");
    }

    [Fact]
    public void More_than_1000_rows_is_invalid()
    {
        var csv = "token\n" + string.Concat(Enumerable.Repeat(T1 + "\n", 1001));

        var act = () => QrImportCsvParser.Parse(csv);

        act.Should().Throw<AppException>().Which.Code.Should().Be("IMPORT_FILE_INVALID");
    }

    [Fact]
    public void Exactly_1000_rows_is_ok()
    {
        var csv = "token\n" + string.Concat(Enumerable.Repeat(T1 + "\n", 1000));

        QrImportCsvParser.Parse(csv).Should().HaveCount(1000);
    }

    [Fact]
    public void Empty_or_oversized_file_is_invalid()
    {
        ((Action)(() => QrImportCsvParser.Parse(Array.Empty<byte>())))
            .Should().Throw<AppException>().Which.Code.Should().Be("IMPORT_FILE_INVALID");
        ((Action)(() => QrImportCsvParser.Parse(new byte[QrImportCsvParser.MaxBytes + 1])))
            .Should().Throw<AppException>().Which.Code.Should().Be("IMPORT_FILE_INVALID");
    }
}
