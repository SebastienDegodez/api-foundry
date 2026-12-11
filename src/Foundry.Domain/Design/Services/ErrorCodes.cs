namespace Foundry.Domain.Design;

/// <summary>
/// The code an error response's status names, as its reason phrase in upper snake case (RFC 9110, and 429 of RFC 6585):
/// <c>404</c> is <c>NOT_FOUND</c>. None for a status that names no error.
/// </summary>
internal static class ErrorCodes
{
    private static readonly Dictionary<string, string> Codes = new(StringComparer.Ordinal)
    {
        ["400"] = "BAD_REQUEST",
        ["401"] = "UNAUTHORIZED",
        ["402"] = "PAYMENT_REQUIRED",
        ["403"] = "FORBIDDEN",
        ["404"] = "NOT_FOUND",
        ["405"] = "METHOD_NOT_ALLOWED",
        ["406"] = "NOT_ACCEPTABLE",
        ["407"] = "PROXY_AUTHENTICATION_REQUIRED",
        ["408"] = "REQUEST_TIMEOUT",
        ["409"] = "CONFLICT",
        ["410"] = "GONE",
        ["411"] = "LENGTH_REQUIRED",
        ["412"] = "PRECONDITION_FAILED",
        ["413"] = "CONTENT_TOO_LARGE",
        ["414"] = "URI_TOO_LONG",
        ["415"] = "UNSUPPORTED_MEDIA_TYPE",
        ["416"] = "RANGE_NOT_SATISFIABLE",
        ["417"] = "EXPECTATION_FAILED",
        ["421"] = "MISDIRECTED_REQUEST",
        ["422"] = "UNPROCESSABLE_CONTENT",
        ["426"] = "UPGRADE_REQUIRED",
        ["429"] = "TOO_MANY_REQUESTS",
        ["500"] = "INTERNAL_SERVER_ERROR",
        ["501"] = "NOT_IMPLEMENTED",
        ["502"] = "BAD_GATEWAY",
        ["503"] = "SERVICE_UNAVAILABLE",
        ["504"] = "GATEWAY_TIMEOUT",
        ["505"] = "HTTP_VERSION_NOT_SUPPORTED",
    };

    internal static string? Of(string status) => Codes.GetValueOrDefault(status);
}
