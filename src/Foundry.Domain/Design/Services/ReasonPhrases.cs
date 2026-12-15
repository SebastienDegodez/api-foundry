namespace Foundry.Domain.Design;

/// <summary>
/// The reason phrase an error response's status names (RFC 9110, and 429 of RFC 6585): <c>404</c> is <c>Not Found</c>.
/// None for a status that names no error.
/// </summary>
internal static class ReasonPhrases
{
    private static readonly Dictionary<string, string> Phrases = new(StringComparer.Ordinal)
    {
        ["400"] = "Bad Request",
        ["401"] = "Unauthorized",
        ["402"] = "Payment Required",
        ["403"] = "Forbidden",
        ["404"] = "Not Found",
        ["405"] = "Method Not Allowed",
        ["406"] = "Not Acceptable",
        ["407"] = "Proxy Authentication Required",
        ["408"] = "Request Timeout",
        ["409"] = "Conflict",
        ["410"] = "Gone",
        ["411"] = "Length Required",
        ["412"] = "Precondition Failed",
        ["413"] = "Content Too Large",
        ["414"] = "URI Too Long",
        ["415"] = "Unsupported Media Type",
        ["416"] = "Range Not Satisfiable",
        ["417"] = "Expectation Failed",
        ["421"] = "Misdirected Request",
        ["422"] = "Unprocessable Content",
        ["426"] = "Upgrade Required",
        ["429"] = "Too Many Requests",
        ["500"] = "Internal Server Error",
        ["501"] = "Not Implemented",
        ["502"] = "Bad Gateway",
        ["503"] = "Service Unavailable",
        ["504"] = "Gateway Timeout",
        ["505"] = "HTTP Version Not Supported",
    };

    internal static string? Of(string status) => Phrases.GetValueOrDefault(status);
}
