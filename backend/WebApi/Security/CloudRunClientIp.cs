using System.Net;
using Microsoft.Extensions.Primitives;

namespace WebApi.Security;

/// <summary>
/// V3-03: trên Cloud Run, Google Front End NỐI IP khách vào cuối <c>X-Forwarded-For</c>; các phần tử phía trước
/// do client tự gửi nên không tin. Lấy phần tử thứ <c>hops</c> tính từ cuối (mặc định 1 = phần tử cuối).
/// </summary>
public static class CloudRunClientIp
{
    public static bool TryPick(StringValues header, int hops, out IPAddress ip)
    {
        ip = IPAddress.None;
        var parts = string.Join(',', header.ToArray())
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (hops < 1 || parts.Length < hops) return false;
        if (!IPAddress.TryParse(parts[^hops], out var parsed)) return false;
        ip = parsed;
        return true;
    }
}
