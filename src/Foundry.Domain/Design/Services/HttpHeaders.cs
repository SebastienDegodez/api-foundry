using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The response headers HTTP itself sends, which a contract does not declare and a divergence never reports (E2.9):
/// <c>content-type</c>, <c>date</c>, <c>server</c>, <c>cache-control</c>, <c>access-control-*</c>…
/// </summary>
internal static class HttpHeaders
{
    private const string Cors = "access-control-";

    private static readonly HashSet<string> Standard =
    [
        "content-type", "content-length", "content-encoding", "content-language", "content-location", "content-range",
        "content-disposition", "date", "server", "connection", "keep-alive", "transfer-encoding", "trailer", "upgrade",
        "vary", "cache-control", "pragma", "etag", "last-modified", "expires", "age", "location", "via", "alt-svc",
        "accept-ranges", "allow", "retry-after", "set-cookie", "strict-transport-security", "x-content-type-options",
        "x-frame-options", "x-xss-protection", "referrer-policy", "content-security-policy", "permissions-policy",
        "www-authenticate", "proxy-authenticate", "timing-allow-origin", "report-to", "nel", "server-timing",
    ];

    internal static bool IsStandard(string name)
    {
        string lowered = PlainText.LowerCaseRoot(name);
        return Standard.Contains(lowered) || lowered.StartsWith(Cors, StringComparison.Ordinal);
    }
}
