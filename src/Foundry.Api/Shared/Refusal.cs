using Microsoft.AspNetCore.WebUtilities;

namespace Foundry.Api.Shared;

/// <summary>
/// A refused request as an RFC 9457 problem (<c>application/problem+json</c>): no <c>type</c> (« about:blank »: the
/// status says what the problem is), so the title is the status' phrase; the detail is the message in the request's
/// language (kept for the clients that show it as it is). Two extension members: the core's reason and its parameters,
/// so that the web page writes the message itself in the language the person chooses afterwards.
/// </summary>
internal sealed record Refusal(string Title, int Status, string Detail, string Reason, IReadOnlyList<string> Parameters)
{
    /// <summary>The media type of a refusal (RFC 9457).</summary>
    public const string MediaType = "application/problem+json";

    public static Refusal Of(int status, string reason, string detail, IReadOnlyList<string> parameters) =>
        new(ReasonPhrases.GetReasonPhrase(status), status, detail, reason, parameters);
}

/// <summary>A refusal and, for a refusal the client retries, after how many seconds (<c>Retry-After</c>).</summary>
internal sealed record RefusalAnswer(Refusal Refusal)
{
    /// <summary>The HTTP status the refusal answers with.</summary>
    public int Status => Refusal.Status;

    public long? RetryAfterSeconds { get; init; }
}
