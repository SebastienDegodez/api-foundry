namespace Foundry.Domain.Catalogue;

/// <summary>
/// The headers HTTP itself gives a meaning to (FR-502, NFR-04): those that negotiate, describe a body, or serve one connection
/// or a proxy. A server, a proxy or the HTTP client of the command line reads, writes, drops or copies them on its own: .NET
/// copies <c>User-Agent</c> into the request that opens a tunnel through a proxy, outside the TLS exchange. A secret goes in none
/// of them but <c>Authorization</c>, which is made for it and stays in the exchange; in a header of the API's own, no one but the
/// API reads it. It holds every header the HTTP client of .NET knows, which a test checks against .NET itself.
/// </summary>
internal static class HttpHeaders
{
    private static readonly string[] Families =
        ["Accept-", "Access-Control-", "Alt-", "Content-", "Cross-Origin-", "Grpc-", "If-", "Keep-", "Proxy-", "Sec-", "Server-", "Set-", "Upgrade-", "X-Content-"];

    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "Accept", "Age", "Allow", "Cache-Control", "Connection", "Cookie", "Cookie2", "Date", "ETag", "Expect", "Expect-CT", "Expires", "Forwarded", "From",
        "Host", "Last-Modified", "Link", "Location", "Max-Forwards", "Origin", "P3P", "Pragma", "Public-Key-Pins", "Range", "Referer", "Referrer-Policy",
        "Refresh", "Retry-After", "Server", "Strict-Transport-Security", "TE", "Timing-Allow-Origin", "Trailer", "Transfer-Encoding", "TSV", "Upgrade", "User-Agent", "Vary", "Via",
        "Warning", "WWW-Authenticate", "X-AspNet-Version", "X-Cache", "X-Frame-Options", "X-MSEdge-Ref", "X-Powered-By", "X-Request-ID", "X-Served-By", "X-UA-Compatible",
        "X-XSS-Protection",
    };

    /// <summary>Whether HTTP itself gives this header a meaning, but <c>Authorization</c>.</summary>
    public static bool Hold(string name) =>
        Names.Contains(name) || Families.Any(family => name.StartsWith(family, StringComparison.OrdinalIgnoreCase));
}
