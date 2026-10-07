using System.Text;
using Domain.Exceptions;

namespace Application.Services;

/// <summary>Một dòng dữ liệu của file nhập mã: số dòng trong file (header = dòng 1) + mã đã chuẩn hoá (có thể rỗng).</summary>
public record QrCsvRow(int Line, string Token);

/// <summary>
/// V3-01: đọc CSV danh sách mã đã in. Hàm thuần — không chạm DB, không kiểm chữ ký.
/// Nhận cột <c>token</c>; không có thì <c>url_trong_qr</c>/<c>url</c> và lấy phần sau <c>#t=</c>.
/// </summary>
public static class QrImportCsvParser
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public const int MaxRows = 1000;

    public static IReadOnlyList<QrCsvRow> Parse(byte[] bytes)
    {
        if (bytes.Length == 0 || bytes.Length > MaxBytes) throw Invalid("File must be 1 byte to 2 MB.");
        string text;
        try { text = new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException) { throw Invalid("File is not valid UTF-8."); }
        return Parse(text);
    }

    public static IReadOnlyList<QrCsvRow> Parse(string text)
    {
        var lines = text.TrimStart('﻿').Split('\n');
        var headerIdx = Array.FindIndex(lines, l => l.Trim().Length > 0);
        if (headerIdx < 0) throw Invalid("File is empty.");

        var header = lines[headerIdx];
        var sep = header.Count(c => c == ';') > header.Count(c => c == ',') ? ';' : ',';
        var cols = Split(header, sep).Select(c => c.ToLowerInvariant()).ToList();

        var col = cols.IndexOf("token");
        var fromUrl = col < 0;
        if (fromUrl) col = cols.IndexOf("url_trong_qr");
        if (col < 0) col = cols.IndexOf("url");
        if (col < 0) throw Invalid("Missing 'token' column.");

        var rows = new List<QrCsvRow>();
        for (var i = headerIdx + 1; i < lines.Length; i++)
        {
            if (lines[i].Trim().Length == 0) continue;
            if (rows.Count == MaxRows) throw Invalid($"At most {MaxRows} rows per file.");
            var cells = Split(lines[i], sep);
            var value = col < cells.Count ? cells[col] : "";
            if (fromUrl)
            {
                var at = value.IndexOf("#t=", StringComparison.OrdinalIgnoreCase);
                value = at < 0 ? "" : value[(at + 3)..];
            }
            rows.Add(new QrCsvRow(i + 1, value.Trim().ToUpperInvariant()));
        }
        return rows;
    }

    // ponytail: không hỗ trợ dấu phân cách nằm trong ô có ngoặc kép — mã/URL không chứa ',' hay ';'.
    private static List<string> Split(string line, char sep) =>
        line.TrimEnd('\r').Split(sep).Select(c => c.Trim().Trim('"').Trim()).ToList();

    private static AppException Invalid(string message) => new("IMPORT_FILE_INVALID", 400, message);
}
