using System.Diagnostics;

namespace WebApi.Middleware;

/// <summary>Một nguồn duy nhất cho traceId — dùng cho response body, log, header X-Trace-Id.</summary>
public static class TraceIds
{
    public static string Current(HttpContext ctx) => Activity.Current?.Id ?? ctx.TraceIdentifier;
}