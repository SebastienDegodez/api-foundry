namespace Foundry.Domain.Traffic;

/// <summary>
/// Where a span carries the bodies of its exchange: OpenTelemetry's <c>http.request.body.content</c> and
/// <c>http.response.body.content</c>, then the aliases the team configured (<c>request_body</c>, <c>response_body</c>)
/// (E2.2). Foundry reads them as they are: the sender configures what it sends and masks it, Foundry filters nothing.
/// </summary>
public sealed record BodyAttributes(AttributeNames Request, AttributeNames Response)
{
    internal const string RequestBody = "http.request.body.content";
    internal const string ResponseBody = "http.response.body.content";

    /// <summary>OpenTelemetry's attributes alone: a team that configured no alias.</summary>
    public static BodyAttributes Standard() => WithAliases([], []);

    /// <summary>OpenTelemetry's attributes, then these aliases, in their order.</summary>
    public static BodyAttributes WithAliases(IEnumerable<string> requestAliases, IEnumerable<string> responseAliases) =>
        new(AttributeNames.Of(RequestBody, requestAliases), AttributeNames.Of(ResponseBody, responseAliases));
}
